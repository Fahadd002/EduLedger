using Cortex.Mediator.Commands;
using EduLedger.Application.Contracts;
using EduLedger.Application.Exceptions;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using EduLedger.Domain.Utilities;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace EduLedger.Application.Features.Payments.Command;

public class ReversePaymentCommandHandler : ICommandHandler<ReversePaymentCommand, PaymentReversalResultDTO>
{
    private readonly IApplicationUnitOfWork _uow;
    public ReversePaymentCommandHandler(IApplicationUnitOfWork uow) { _uow = uow; }

    public async Task<PaymentReversalResultDTO> Handle(ReversePaymentCommand command, CancellationToken cancellationToken)
    {
        var reason = (command.Reason ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reversal reason is required.");

        var now = DateTimeOffset.UtcNow;
        var reversedAt = command.ReversedAt ?? now;
        if (reversedAt > now)
            throw new ArgumentException("Reversal time cannot be in the future.");

        await _uow.BeginTransactionAsync(cancellationToken);
        IdempotencyRecord? idempotencyRecord = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(command.IdempotencyKey))
            {
                var key = command.IdempotencyKey.Trim();
                if (key.Length > 128) throw new ArgumentException("Idempotency key cannot exceed 128 characters.");
                var (record, created) = await _uow.IdempotencyRepository.TryCreateAsync(key, "reverse-payment", cancellationToken);
                if (record is null) throw new InvalidOperationException("Could not create idempotency record.");
                if (record.Operation != "reverse-payment") throw new ConflictException("Idempotency key is already used for a different operation.");
                if (!created)
                {
                    if (!string.IsNullOrWhiteSpace(record.ResponseJson))
                    {
                        var previous = JsonSerializer.Deserialize<PaymentReversalResultDTO>(record.ResponseJson);
                        await _uow.RollbackTransactionAsync(cancellationToken);
                        if (previous is null) throw new InvalidOperationException("Stored idempotency response is invalid.");
                        return previous;
                    }
                    await _uow.RollbackTransactionAsync(cancellationToken);
                    throw new ConflictException("A request with this idempotency key is already in progress.");
                }
                idempotencyRecord = record;
            }

            var payment = await _uow.PaymentRepository.GetByIdWithDetailsAsync(command.PaymentId, cancellationToken);
            if (payment is null) throw new NotFoundException("Payment not found.");
            if (payment.Reversal is not null) throw new ConflictException("Payment is already reversed.");

            var enrollment = await _uow.EnrollmentRepository.GetLatestByStudentIdWithPaymentsAsync(
                payment.Enrollment.StudentId,
                cancellationToken);
            if (enrollment is null) throw new NotFoundException("Student enrollment not found.");

            var reversal = new PaymentReversal
            {
                Id = IdentityGenerator.NewSequentialGuid(),
                PaymentId = payment.Id,
                Reason = reason,
                ReversedAt = reversedAt,
                CreatedAt = now
            };

            await _uow.PaymentReversalRepository.AddAsync(reversal, cancellationToken);
            await _uow.SaveAsync(cancellationToken);

            var paid = enrollment.Payments.Where(p => p.Reversal == null).Sum(p => p.Amount) - payment.Amount;
            paid = Math.Max(0, paid);

            var result = new PaymentReversalResultDTO
            {
                ReversalId = reversal.Id,
                PaymentId = payment.Id,
                ReceiptNumber = payment.ReceiptNumber,
                Amount = payment.Amount,
                Reason = reversal.Reason,
                ReversedAt = reversal.ReversedAt,
                EnrollmentId = enrollment.Id,
                TotalPayable = enrollment.TotalPayable,
                TotalPaid = paid,
                CurrentDue = enrollment.TotalPayable - paid
            };

            if (idempotencyRecord is not null)
            {
                idempotencyRecord.ResponseJson = JsonSerializer.Serialize(result);
                await _uow.SaveAsync(cancellationToken);
            }

            await _uow.CommitTransactionAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateException)
        {
            await _uow.RollbackTransactionAsync(cancellationToken);
            throw new ConflictException("Payment is already reversed.");
        }
        catch
        {
            await _uow.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }
}

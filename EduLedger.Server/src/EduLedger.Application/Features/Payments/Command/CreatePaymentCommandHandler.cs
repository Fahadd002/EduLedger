using Cortex.Mediator.Commands;
using EduLedger.Application.Contracts;
using EduLedger.Application.Exceptions;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using EduLedger.Domain.Utilities;
using System.Text.Json;

namespace EduLedger.Application.Features.Payments.Command;

public class CreatePaymentCommandHandler : ICommandHandler<CreatePaymentCommand, PaymentResultDTO>
{
    private readonly IApplicationUnitOfWork _uow;
    public CreatePaymentCommandHandler(IApplicationUnitOfWork uow) { _uow = uow; }

    public async Task<PaymentResultDTO> Handle(CreatePaymentCommand command, CancellationToken cancellationToken)
    {
        if (command.Amount <= 0) throw new ArgumentException("Payment amount must be greater than zero.");

        var branch = await _uow.BranchRepository.GetByIdAsync(command.ReceivingBranchId, cancellationToken);
        if (branch is null) throw new NotFoundException("Receiving branch not found.");

        var now = DateTimeOffset.UtcNow;
        var receivedAt = command.ReceivedAt ?? now;
        if (receivedAt > now)
            throw new ArgumentException("Received time cannot be in the future.");

        await _uow.BeginTransactionAsync(cancellationToken);
        IdempotencyRecord? idempotencyRecord = null;
        try
        {
            if (!string.IsNullOrWhiteSpace(command.IdempotencyKey))
            {
                var key = command.IdempotencyKey.Trim();
                if (key.Length > 128) throw new ArgumentException("Idempotency key cannot exceed 128 characters.");
                var (record, created) = await _uow.IdempotencyRepository.TryCreateAsync(key, "create-payment", cancellationToken);
                if (record is null) throw new InvalidOperationException("Could not create idempotency record.");
                if (record.Operation != "create-payment") throw new ConflictException("Idempotency key is already used for a different operation.");
                if (!created)
                {
                    if (!string.IsNullOrWhiteSpace(record.ResponseJson))
                    {
                        var previous = JsonSerializer.Deserialize<PaymentResultDTO>(record.ResponseJson);
                        await _uow.RollbackTransactionAsync(cancellationToken);
                        if (previous is null) throw new InvalidOperationException("Stored idempotency response is invalid.");
                        return previous;
                    }
                    await _uow.RollbackTransactionAsync(cancellationToken);
                    throw new ConflictException("A request with this idempotency key is already in progress.");
                }
                idempotencyRecord = record;
            }

            var enrollment = await _uow.EnrollmentRepository.GetLatestByStudentIdWithPaymentsAsync(command.StudentId, cancellationToken);
            if (enrollment is null) throw new NotFoundException("Student enrollment not found.");

            var paid = enrollment.Payments.Where(p => p.Reversal == null).Sum(p => p.Amount);
            var due = enrollment.TotalPayable - paid;
            if (command.Amount > due)
                throw new UnprocessableEntityException($"Payment amount exceeds current due. Current due is {due}.");

            var nextNumber = await _uow.BranchReceiptCounterRepository.GetNextReceiptNumberAsync(command.ReceivingBranchId, cancellationToken);
            var receipt = BuildReceiptNumber(branch.BranchNumber, nextNumber);

            var payment = new Payment
            {
                Id = IdentityGenerator.NewSequentialGuid(),
                EnrollmentId = enrollment.Id,
                ReceivingBranchId = command.ReceivingBranchId,
                ReceiptNumber = receipt,
                Amount = command.Amount,
                ReceivedAt = receivedAt,
                CreatedAt = now
            };

            await _uow.PaymentRepository.AddAsync(payment, cancellationToken);
            await _uow.SaveAsync(cancellationToken);

            var newPaid = paid + command.Amount;
            var result = new PaymentResultDTO
            {
                PaymentId = payment.Id,
                EnrollmentId = enrollment.Id,
                ReceivingBranchId = command.ReceivingBranchId,
                ReceiptNumber = payment.ReceiptNumber,
                Amount = payment.Amount,
                ReceivedAt = payment.ReceivedAt,
                TotalPayable = enrollment.TotalPayable,
                TotalPaid = newPaid,
                CurrentDue = enrollment.TotalPayable - newPaid
            };

            if (idempotencyRecord is not null)
            {
                idempotencyRecord.ResponseJson = JsonSerializer.Serialize(result);
                await _uow.SaveAsync(cancellationToken);
            }

            await _uow.CommitTransactionAsync(cancellationToken);
            return result;
        }
        catch
        {
            await _uow.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    private static string BuildReceiptNumber(short branchNumber, long sequence)
    {
        // 10 digits total: 3-digit branch number + 7-digit per-branch sequence.
        if (branchNumber < 0 || branchNumber > 999) throw new InvalidOperationException("Branch number exceeds receipt format.");
        if (sequence < 0 || sequence > 9_999_999) throw new InvalidOperationException("Receipt number range exceeded for branch.");
        return $"{branchNumber:D3}{sequence:D7}";
    }
}

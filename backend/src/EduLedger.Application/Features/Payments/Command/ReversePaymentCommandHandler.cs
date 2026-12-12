using Cortex.Mediator.Commands;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Application.Exceptions;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using EduLedger.Domain.Utilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace EduLedger.Application.Features.Payments.Command;

public class ReversePaymentCommandHandler : ICommandHandler<ReversePaymentCommand, PaymentReversalResultDTO>
{
    private readonly IApplicationUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;
    private readonly ILogger<ReversePaymentCommandHandler> _logger;

    public ReversePaymentCommandHandler(
        IApplicationUnitOfWork unitOfWork,
        ICacheService cache,
        ILogger<ReversePaymentCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _cache = cache;
        _logger = logger;
    }

    public async Task<PaymentReversalResultDTO> Handle(ReversePaymentCommand command, CancellationToken cancellationToken)
    {
        var reason = (command.Reason ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Reversal reason is required.");

        var now = DateTimeOffset.UtcNow;
        var reversedAt = command.ReversedAt ?? now;
        if (reversedAt > now)
            throw new ArgumentException("Reversal time cannot be in the future.");

        var idempotencyKey = command.IdempotencyKey?.Trim();
        if (idempotencyKey is null || !Guid.TryParse(idempotencyKey, out _))
            throw new ArgumentException("A valid Idempotency-Key UUID is required.");

        var idempotencyResponseKey = CacheKeys.IdempotencyResponse("reverse-payment", idempotencyKey);
        var cachedResponse = await _cache.TryGetAsync<PaymentReversalResultDTO>(
            idempotencyResponseKey,
            cancellationToken);
        if (cachedResponse.Value is not null)
            return cachedResponse.Value;

        var studentId = await _unitOfWork.PaymentRepository.GetStudentIdByPaymentIdAsync(
            command.PaymentId,
            cancellationToken);
        if (studentId is null)
            throw new NotFoundException("Payment not found.");

        var idempotencyLock = await DistributedLockHelper.TryAcquireOrUseDatabaseLockAsync(
            _cache,
            _logger,
            CacheKeys.IdempotencyLock(idempotencyKey),
            "A request with this idempotency key is already in progress.",
            cancellationToken);
        await using var idempotencyLockLease = idempotencyLock;

        var studentLock = await DistributedLockHelper.TryAcquireOrUseDatabaseLockAsync(
            _cache,
            _logger,
            CacheKeys.StudentLock(studentId.Value),
            "Another payment or reversal for this student is in progress.",
            cancellationToken);
        await using var studentLockLease = studentLock;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        IdempotencyRecord? idempotencyRecord = null;
        try
        {
            if (idempotencyKey is not null)
            {
                var (record, created) = await _unitOfWork.IdempotencyRepository.TryCreateAsync(idempotencyKey, "reverse-payment", cancellationToken);
                if (record is null) throw new InvalidOperationException("Could not create idempotency record.");
                if (record.Operation != "reverse-payment") throw new ConflictException("Idempotency key is already used for a different operation.");
                if (!created)
                {
                    if (!string.IsNullOrWhiteSpace(record.ResponseJson))
                    {
                        var previous = JsonSerializer.Deserialize<PaymentReversalResultDTO>(record.ResponseJson);
                        await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                        if (previous is null) throw new InvalidOperationException("Stored idempotency response is invalid.");
                        if (idempotencyResponseKey is not null)
                            await _cache.TrySetAsync(
                                idempotencyResponseKey,
                                previous,
                                TimeSpan.FromHours(24),
                                cancellationToken);
                        return previous;
                    }
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    throw new ConflictException("A request with this idempotency key is already in progress.");
                }
                idempotencyRecord = record;
            }

            var payment = await _unitOfWork.PaymentRepository.GetByIdWithDetailsAsync(command.PaymentId, cancellationToken);
            if (payment is null) throw new NotFoundException("Payment not found.");
            if (payment.Reversal is not null) throw new ConflictException("Payment is already reversed.");

            var enrollment = await _unitOfWork.EnrollmentRepository.GetLatestByStudentIdWithPaymentsAsync(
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

            await _unitOfWork.PaymentReversalRepository.AddAsync(reversal, cancellationToken);
            await _unitOfWork.SaveAsync(cancellationToken);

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
                await _unitOfWork.SaveAsync(cancellationToken);
            }

            await _unitOfWork.CommitTransactionAsync(cancellationToken);
            if (idempotencyResponseKey is not null)
                await _cache.TrySetAsync(
                    idempotencyResponseKey,
                    result,
                    TimeSpan.FromHours(24),
                    cancellationToken);
            return result;
        }
        catch (DbUpdateException)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw new ConflictException("Payment is already reversed.");
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }
}

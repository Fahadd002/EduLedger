using Cortex.Mediator.Commands;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Application.Exceptions;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using EduLedger.Domain.Utilities;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace EduLedger.Application.Features.Payments.Command;

public class CreatePaymentCommandHandler : ICommandHandler<CreatePaymentCommand, PaymentResultDTO>
{
    private readonly IApplicationUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;
    private readonly ILogger<CreatePaymentCommandHandler> _logger;

    public CreatePaymentCommandHandler(
        IApplicationUnitOfWork unitOfWork,
        ICacheService cache,
        ILogger<CreatePaymentCommandHandler> logger)
    {
        _unitOfWork = unitOfWork;
        _cache = cache;
        _logger = logger;
    }

    public async Task<PaymentResultDTO> Handle(CreatePaymentCommand command, CancellationToken cancellationToken)
    {
        if (command.Amount <= 0) throw new ArgumentException("Payment amount must be greater than zero.");

        var branch = await _unitOfWork.BranchRepository.GetByIdAsync(command.ReceivingBranchId, cancellationToken);
        if (branch is null) throw new NotFoundException("Receiving branch not found.");

        var now = DateTimeOffset.UtcNow;
        var receivedAt = command.ReceivedAt ?? now;
        if (receivedAt > now)
            throw new ArgumentException("Received time cannot be in the future.");

        var idempotencyKey = command.IdempotencyKey?.Trim();
        if (idempotencyKey is null || !Guid.TryParse(idempotencyKey, out _))
            throw new ArgumentException("A valid Idempotency-Key UUID is required.");

        var idempotencyResponseKey = CacheKeys.IdempotencyResponse("create-payment", idempotencyKey);
        var cachedResponse = await _cache.TryGetAsync<PaymentResultDTO>(idempotencyResponseKey, cancellationToken);
        if (cachedResponse.Value is not null)
            return cachedResponse.Value;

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
            CacheKeys.StudentLock(command.StudentId),
            "Another payment or reversal for this student is in progress.",
            cancellationToken);
        await using var studentLockLease = studentLock;

        var receiptLock = await DistributedLockHelper.TryAcquireOrUseDatabaseLockAsync(
            _cache,
            _logger,
            CacheKeys.BranchReceiptLock(command.ReceivingBranchId),
            "Another payment is being processed for this branch. Please try again.",
            cancellationToken);
        await using var receiptLockLease = receiptLock;

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        IdempotencyRecord? idempotencyRecord = null;

        try
        {
            if (idempotencyKey is not null)
            {
                var (record, created) = await _unitOfWork.IdempotencyRepository.TryCreateAsync(idempotencyKey, "create-payment", cancellationToken);
                if (record is null) throw new InvalidOperationException("Could not create idempotency record.");
             
                if (record.Operation != "create-payment") throw new ConflictException("Idempotency key is already used for a different operation.");
                if (!created)
                {
                    if (!string.IsNullOrWhiteSpace(record.ResponseJson))
                    {
                        var previous = JsonSerializer.Deserialize<PaymentResultDTO>(record.ResponseJson);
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

            var enrollment = await _unitOfWork.EnrollmentRepository.GetLatestByStudentIdWithPaymentsAsync(command.StudentId, cancellationToken);
            if (enrollment is null) throw new NotFoundException("Student enrollment not found.");

            var paid = enrollment.Payments.Where(p => p.Reversal == null).Sum(p => p.Amount);
            var due = enrollment.TotalPayable - paid;
            if (command.Amount > due)
                throw new UnprocessableEntityException($"Payment amount exceeds current due. Current due is {due}.");

            var nextNumber = await _unitOfWork.BranchReceiptCounterRepository.GetNextReceiptNumberAsync(command.ReceivingBranchId, cancellationToken);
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

            await _unitOfWork.PaymentRepository.AddAsync(payment, cancellationToken);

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
                idempotencyRecord.ResponseJson = JsonSerializer.Serialize(result);

            await _unitOfWork.SaveAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);
            if (idempotencyResponseKey is not null)
                await _cache.TrySetAsync(
                    idempotencyResponseKey,
                    result,
                    TimeSpan.FromHours(24),
                    cancellationToken);
            return result;
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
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

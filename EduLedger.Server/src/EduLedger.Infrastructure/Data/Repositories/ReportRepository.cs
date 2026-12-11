using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.DTOs;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class ReportRepository : IReportRepository
{
    private readonly ApplicationDbContext _db;
    private readonly TimeZoneInfo _timeZone;

    public ReportRepository(ApplicationDbContext db, TimeZoneInfo timeZone)
    {
        _db = db;
        _timeZone = timeZone;
    }

    public async Task<DailyCollectionReportDTO?> GetDailyCollectionAsync(Guid branchId, DateOnly date, CancellationToken cancellationToken)
    {
        var branch = await _db.Branches.AsNoTracking().FirstOrDefaultAsync(x => x.Id == branchId, cancellationToken);
        if (branch is null) return null;

        var localStart = date.ToDateTime(TimeOnly.MinValue);
        var localEnd = date.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var start = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localStart, _timeZone));
        var end = new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localEnd, _timeZone));

        var payments = await _db.Payments
            .AsNoTracking()
            .Include(x => x.Enrollment).ThenInclude(e => e.Student)
            .Include(x => x.Reversal)
            .Where(x => x.ReceivingBranchId == branchId && x.ReceivedAt >= start && x.ReceivedAt < end)
            .OrderBy(x => x.ReceivedAt)
            .ToListAsync(cancellationToken);

        var reversals = await _db.PaymentReversals
            .AsNoTracking()
            .Include(x => x.Payment).ThenInclude(p => p.Enrollment).ThenInclude(e => e.Student)
            .Where(x => x.Payment.ReceivingBranchId == branchId && x.ReversedAt >= start && x.ReversedAt < end)
            .OrderBy(x => x.ReversedAt)
            .ToListAsync(cancellationToken);

        var totalCollection = payments.Sum(x => x.Amount);
        var totalReversal = reversals.Sum(x => x.Payment.Amount);

        return new DailyCollectionReportDTO
        {
            BranchId = branch.Id,
            BranchName = branch.Name,
            Date = date,
            TotalCollection = totalCollection,
            TotalReversal = totalReversal,
            NetCollection = totalCollection - totalReversal,
            Payments = payments.Select(p => new CollectionPaymentItemDTO
            {
                PaymentId = p.Id,
                ReceiptNumber = p.ReceiptNumber,
                StudentId = p.Enrollment.StudentId,
                StudentName = p.Enrollment.Student.FullName,
                Amount = p.Amount,
                ReceivedAt = p.ReceivedAt,
                IsReversed = p.Reversal != null
            }).ToList(),
            Reversals = reversals.Select(r => new CollectionReversalItemDTO
            {
                ReversalId = r.Id,
                PaymentId = r.PaymentId,
                ReceiptNumber = r.Payment.ReceiptNumber,
                StudentId = r.Payment.Enrollment.StudentId,
                StudentName = r.Payment.Enrollment.Student.FullName,
                Amount = r.Payment.Amount,
                ReversedAt = r.ReversedAt,
                Reason = r.Reason
            }).ToList()
        };
    }
}

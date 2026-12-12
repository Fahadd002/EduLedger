using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class ReportRepository : Repository<Payment, Guid>, IReportRepository
{
    public ReportRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<DailyCollectionReportDTO?> GetDailyCollectionAsync(Guid branchId, DateOnly date, CancellationToken cancellationToken)
    {
        var branchRepository = new BranchRepository(_dbContext);
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);
        if (branch is null) return null;

        var (start, end) = DailyCollectionDateRange.GetUtcRange(date, TimeZoneInfo.FindSystemTimeZoneById("Asia/Dhaka"));

        var payments = (await GetAsync(
            filter: x => x.ReceivingBranchId == branchId && x.ReceivedAt >= start && x.ReceivedAt < end,
            include: q => q.Include(x => x.Enrollment).ThenInclude(e => e.Student).Include(x => x.Reversal!),
            cancellationToken: cancellationToken))
            .OrderBy(x => x.ReceivedAt)
            .ToList();

        var reversalRepository = new PaymentReversalRepository(_dbContext);
        var reversals = (await reversalRepository.GetAsync(
            filter: x => x.Payment.ReceivingBranchId == branchId && x.ReversedAt >= start && x.ReversedAt < end,
            include: q => q.Include(x => x.Payment).ThenInclude(p => p.Enrollment).ThenInclude(e => e.Student),
            cancellationToken: cancellationToken))
            .OrderBy(x => x.ReversedAt)
            .ToList();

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

    public async Task<BranchDueReportDTO?> GetBranchDueReportAsync(Guid branchId, CancellationToken cancellationToken)
    {
        var branchRepository = new BranchRepository(_dbContext);
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);
        if (branch is null) return null;

        var enrollmentRepository = new EnrollmentRepository(_dbContext);
        var enrollments = await enrollmentRepository.GetAllEnrollmentsAsync(null, null, cancellationToken);

        var branchEnrollments = enrollments.Where(x => x.BranchId == branchId).ToList();

        var programs = branchEnrollments
            .GroupBy(x => new { x.ProgramId, ProgramName = x.Program.Name })
            .Select(g =>
            {
                var totalDue = g.Sum(e =>
                {
                    var paid = e.Payments.Where(p => p.Reversal == null).Sum(p => p.Amount);
                    return e.TotalPayable - paid;
                });

                return new BranchDueProgramDTO
                {
                    ProgramId = g.Key.ProgramId,
                    ProgramName = g.Key.ProgramName,
                    TotalDue = totalDue,
                    StudentCount = g.Select(x => x.StudentId).Distinct().Count()
                };
            })
            .OrderBy(x => x.ProgramName)
            .ToList();

        return new BranchDueReportDTO
        {
            BranchId = branch.Id,
            BranchName = branch.Name,
            TotalDue = programs.Sum(x => x.TotalDue),
            Programs = programs
        };
    }
}
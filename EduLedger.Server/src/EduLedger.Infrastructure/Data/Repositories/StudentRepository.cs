using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class StudentRepository : Repository<Student, Guid>, IStudentRepository
{
    private readonly ApplicationDbContext _db;
    public StudentRepository(ApplicationDbContext db) : base(db) { _db = db; }

    public async Task<IList<StudentListItemDTO>> GetStudentsAsync(string? name, string? mobile, CancellationToken cancellationToken)
    {
        var q = _db.Enrollments
            .AsNoTracking()
            .Include(x => x.Student)
            .Include(x => x.Program)
            .Include(x => x.Payments).ThenInclude(p => p.Reversal)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(name))
        {
            var n = name.Trim();
            q = q.Where(x => EF.Functions.ILike(x.Student.FullName, $"%{n}%"));
        }
        if (!string.IsNullOrWhiteSpace(mobile))
        {
            var m = mobile.Trim();
            q = q.Where(x => x.Student.Mobile.Contains(m));
        }

        var list = await q
            .OrderByDescending(x => x.EnrolledAt)
            .ToListAsync(cancellationToken);

        return list.Select(e =>
        {
            var paid = e.Payments.Where(p => p.Reversal == null).Sum(p => p.Amount);
            return new StudentListItemDTO
            {
                StudentId = e.StudentId,
                EnrollmentId = e.Id,
                StudentName = e.Student.FullName,
                Mobile = e.Student.Mobile,
                ProgramName = e.Program.Name,
                TotalPayable = e.TotalPayable,
                TotalPaid = paid,
                CurrentDue = e.TotalPayable - paid
            };
        }).ToList();
    }

    public async Task<StudentDetailsDTO?> GetStudentDetailsAsync(Guid studentId, CancellationToken cancellationToken)
    {
        var enrollment = await _db.Enrollments
            .AsNoTracking()
            .Include(x => x.Student)
            .Include(x => x.Branch)
            .Include(x => x.Program)
            .Include(x => x.EnrollmentCourses).ThenInclude(ec => ec.Course)
            .Include(x => x.Payments).ThenInclude(p => p.Reversal)
            .Include(x => x.Payments).ThenInclude(p => p.ReceivingBranch)
            .Where(x => x.StudentId == studentId)
            .OrderByDescending(x => x.EnrolledAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (enrollment is null) return null;

        var payments = enrollment.Payments
            .OrderByDescending(p => p.ReceivedAt)
            .Select(p => new PaymentHistoryDTO
            {
                PaymentId = p.Id,
                ReceiptNumber = p.ReceiptNumber,
                Amount = p.Amount,
                ReceivedAt = p.ReceivedAt,
                ReceivingBranchId = p.ReceivingBranchId,
                ReceivingBranchName = p.ReceivingBranch.Name,
                IsReversed = p.Reversal != null,
                ReversalReason = p.Reversal?.Reason,
                ReversedAt = p.Reversal?.ReversedAt
            })
            .ToList();

        var reversals = enrollment.Payments
            .Where(p => p.Reversal != null)
            .Select(p => new ReversalHistoryDTO
            {
                ReversalId = p.Reversal!.Id,
                PaymentId = p.Id,
                ReceiptNumber = p.ReceiptNumber,
                Amount = p.Amount,
                Reason = p.Reversal!.Reason,
                ReversedAt = p.Reversal!.ReversedAt,
                ReceivingBranchId = p.ReceivingBranchId,
                ReceivingBranchName = p.ReceivingBranch.Name
            })
            .OrderByDescending(x => x.ReversedAt)
            .ToList();

        var totalPaid = enrollment.Payments.Where(p => p.Reversal == null).Sum(p => p.Amount);

        return new StudentDetailsDTO
        {
            StudentId = enrollment.StudentId,
            FullName = enrollment.Student.FullName,
            Mobile = enrollment.Student.Mobile,
            EnrollmentId = enrollment.Id,
            EnrollmentBranchId = enrollment.BranchId,
            EnrollmentBranchName = enrollment.Branch.Name,
            ProgramId = enrollment.ProgramId,
            ProgramName = enrollment.Program.Name,
            DiscountPercent = enrollment.DiscountPercent,
            TotalFee = enrollment.TotalFee,
            TotalDiscount = enrollment.TotalDiscount,
            TotalPayable = enrollment.TotalPayable,
            TotalPayment = totalPaid,
            CurrentDue = enrollment.TotalPayable - totalPaid,
            EnrolledAt = enrollment.EnrolledAt,
            Courses = enrollment.EnrollmentCourses
                .OrderBy(c => c.CourseNameSnapshot)
                .Select(c => new StudentCourseDTO
                {
                    CourseId = c.CourseId,
                    CourseName = c.CourseNameSnapshot,
                    UnitFee = c.UnitFee,
                    DiscountAmount = c.DiscountAmount,
                    PayableAmount = c.PayableAmount
                }).ToList(),
            PaymentHistory = payments,
            ReversalHistory = reversals
        };
    }
}

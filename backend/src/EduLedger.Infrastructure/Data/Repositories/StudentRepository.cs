using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;

namespace EduLedger.Infrastructure.Data.Repositories;

public class StudentRepository : Repository<Student, Guid>, IStudentRepository
{
    public StudentRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<IList<StudentListItemDTO>> GetStudentsAsync(string? name, string? mobile, CancellationToken cancellationToken)
    {
        var (items, _, _) = await GetStudentsPagedAsync(name, mobile, 1, int.MaxValue, cancellationToken);
        return items;
    }

    public async Task<(IList<StudentListItemDTO> Items, int Total, int TotalDisplay)> GetStudentsPagedAsync(string? name, string? mobile, int pageIndex, int pageSize, CancellationToken cancellationToken)
    {
        var enrollmentRepository = new EnrollmentRepository(_dbContext);
        var list = await enrollmentRepository.GetAllEnrollmentsAsync(name, mobile, cancellationToken);

        var mapped = list.Select(e =>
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

        var total = mapped.Count;
        var page = pageIndex < 1 ? 1 : pageIndex;
        var size = pageSize < 1 ? 10 : pageSize;
        var items = mapped.Skip((page - 1) * size).Take(size).ToList();
        return (items, total, total);
    }

    public async Task<StudentDetailsDTO?> GetStudentDetailsAsync(Guid studentId, CancellationToken cancellationToken)
    {
        var enrollmentRepository = new EnrollmentRepository(_dbContext);
        var list = await enrollmentRepository.GetAllEnrollmentsAsync(null, null, cancellationToken);
        var enrollment = list.FirstOrDefault(x => x.StudentId == studentId);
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

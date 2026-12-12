using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class EnrollmentRepository : Repository<Enrollment, Guid>, IEnrollmentRepository
{
    public EnrollmentRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<Enrollment?> GetLatestByStudentIdWithPaymentsAsync(Guid studentId, CancellationToken cancellationToken)
    {
        var enrollments = await GetAsync(
            filter: x => x.StudentId == studentId,
            orderBy: q => q.OrderByDescending(x => x.EnrolledAt),
            include: null,
            isTrackingOff: false,
            cancellationToken: cancellationToken);

        var enrollment = enrollments.FirstOrDefault();
        if (enrollment is null) return null;

        await _dbContext.Entry(enrollment).Collection(x => x.Payments).Query().Include(p => p.Reversal).LoadAsync(cancellationToken);
        return enrollment;
    }

    public async Task<IList<Enrollment>> GetAllEnrollmentsAsync(string? name, string? mobile, CancellationToken cancellationToken)
    {
        var nameValue = string.IsNullOrWhiteSpace(name) ? null : name.Trim();
        var mobileValue = string.IsNullOrWhiteSpace(mobile) ? null : mobile.Trim();

        var list = await GetAsync(
            filter: x =>
                (nameValue == null || x.Student.FullName.ToLower().Contains(nameValue.ToLower())) &&
                (mobileValue == null || x.Student.Mobile.Contains(mobileValue)),
            include: q => q
                .Include(x => x.Student)
                .Include(x => x.Branch)
                .Include(x => x.Program)
                .Include(x => x.EnrollmentCourses).ThenInclude(ec => ec.Course)
                .Include(x => x.Payments).ThenInclude(p => p.Reversal)
                .Include(x => x.Payments).ThenInclude(p => p.ReceivingBranch),
            cancellationToken: cancellationToken);

        return list.OrderByDescending(x => x.EnrolledAt).ToList();
    }
}
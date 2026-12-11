using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class EnrollmentRepository : Repository<Enrollment, Guid>, IEnrollmentRepository
{
    private readonly ApplicationDbContext _db;
    public EnrollmentRepository(ApplicationDbContext db) : base(db) { _db = db; }

    public async Task<Enrollment?> GetLatestByStudentIdWithPaymentsAsync(Guid studentId, CancellationToken cancellationToken)
    {
        var enrollment = await _db.Enrollments
            .Where(x => x.StudentId == studentId)
            .OrderByDescending(x => x.EnrolledAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (enrollment is null) return null;

        // Lock enrollment row when inside a transaction to prevent over-payment races.
        if (_db.Database.CurrentTransaction is not null)
        {
            await _db.Database.ExecuteSqlRawAsync(
                "SELECT 1 FROM \"Enrollments\" WHERE \"Id\" = {0} FOR UPDATE",
                new object[] { enrollment.Id },
                cancellationToken);
        }

        await _db.Entry(enrollment).Collection(x => x.Payments).Query().Include(p => p.Reversal).LoadAsync(cancellationToken);
        return enrollment;
    }
}

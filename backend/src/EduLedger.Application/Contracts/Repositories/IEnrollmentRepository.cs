using EduLedger.Domain.Contracts;
using EduLedger.Domain.Entities;

namespace EduLedger.Application.Contracts.Repositories;

public interface IEnrollmentRepository : IRepository<Enrollment, Guid>
{
    Task<Enrollment?> GetLatestByStudentIdWithPaymentsAsync(Guid studentId, CancellationToken cancellationToken);
    Task<IList<Enrollment>> GetAllEnrollmentsAsync(string? name, string? mobile, CancellationToken cancellationToken);
}
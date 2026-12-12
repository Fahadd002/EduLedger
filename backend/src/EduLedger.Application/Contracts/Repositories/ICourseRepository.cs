using EduLedger.Domain.Contracts;
using EduLedger.Domain.Entities;

namespace EduLedger.Application.Contracts.Repositories;

public interface ICourseRepository : IRepository<Course, Guid>
{
    Task<Course?> GetByNameAsync(string name, CancellationToken cancellationToken);
}


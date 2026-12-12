using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.Entities;

namespace EduLedger.Infrastructure.Data.Repositories;

public class CourseRepository : Repository<Course, Guid>, ICourseRepository
{
    public CourseRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<Course?> GetByNameAsync(string name, CancellationToken cancellationToken)
    {
        var result = await GetAsync(x => x.Name == name, include: null, cancellationToken: cancellationToken);
        return result.FirstOrDefault();
    }
}

using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class CourseRepository : Repository<Course, Guid>, ICourseRepository
{
    private readonly ApplicationDbContext _db;
    public CourseRepository(ApplicationDbContext db) : base(db) { _db = db; }

    public async Task<Course?> GetByNameAsync(string name, CancellationToken cancellationToken)
    {
        return await _db.Courses.FirstOrDefaultAsync(x => x.Name == name, cancellationToken);
    }
}

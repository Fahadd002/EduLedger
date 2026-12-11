using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class TrainingProgramRepository : Repository<TrainingProgram, Guid>, ITrainingProgramRepository
{
    private readonly ApplicationDbContext _db;
    public TrainingProgramRepository(ApplicationDbContext db) : base(db) { _db = db; }

    public async Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken)
    {
        return await _db.TrainingPrograms.AnyAsync(x => x.Name == name && (!excludeId.HasValue || x.Id != excludeId.Value), cancellationToken);
    }

    public async Task<TrainingProgram?> GetByIdWithCoursesAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _db.TrainingPrograms
            .Include(x => x.ProgramCourses)
            .ThenInclude(pc => pc.Course)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IList<ProgramDTO>> GetAllWithCoursesAsync(CancellationToken cancellationToken)
    {
        var programs = await _db.TrainingPrograms
            .AsNoTracking()
            .Include(x => x.ProgramCourses)
            .ThenInclude(pc => pc.Course)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        return programs.Select(MapProgram).ToList();
    }

    public static ProgramDTO MapProgram(TrainingProgram p)
    {
        var courses = p.ProgramCourses
            .Select(pc => new ProgramCourseDTO
            {
                CourseId = pc.CourseId,
                CourseName = pc.Course.Name,
                Description = pc.Course.Description,
                Fee = pc.Course.Fee,
                IsActive = pc.Course.IsActive
            })
            .OrderBy(x => x.CourseName)
            .ToList();

        return new ProgramDTO
        {
            Id = p.Id,
            Name = p.Name,
            Description = p.Description,
            StartDate = p.StartDate,
            EndDate = p.EndDate,
            IsActive = p.IsActive,
            TotalFee = courses.Sum(x => x.Fee),
            Courses = courses
        };
    }
}

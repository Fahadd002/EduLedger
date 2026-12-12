using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class TrainingProgramRepository : Repository<TrainingProgram, Guid>, ITrainingProgramRepository
{
    public TrainingProgramRepository(ApplicationDbContext dbContext) : base(dbContext)
    {
    }

    public async Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken)
    {
        return await GetCountAsync(x => x.Name == name && (!excludeId.HasValue || x.Id != excludeId.Value), cancellationToken) > 0;
    }

    public async Task<TrainingProgram?> GetByIdWithCoursesAsync(Guid id, CancellationToken cancellationToken)
    {
        var result = await GetAsync(
            filter: x => x.Id == id,
            include: q => q.Include(x => x.ProgramCourses).ThenInclude(pc => pc.Course),
            cancellationToken: cancellationToken);

        return result.FirstOrDefault();
    }

    public async Task<IList<ProgramDTO>> GetAllWithCoursesAsync(CancellationToken cancellationToken)
    {
        var programs = await GetDynamicAsync(
            filter: null,
            orderBy: "CreatedAt DESC",
            include: q => q.Include(x => x.ProgramCourses).ThenInclude(pc => pc.Course),
            isTrackingOff: true,
            cancellationToken: cancellationToken);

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

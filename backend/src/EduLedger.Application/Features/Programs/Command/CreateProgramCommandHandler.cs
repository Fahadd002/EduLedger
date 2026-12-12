using Cortex.Mediator.Commands;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Application.Exceptions;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using EduLedger.Domain.Utilities;

namespace EduLedger.Application.Features.Programs.Command;

public class CreateProgramCommandHandler : ICommandHandler<CreateProgramCommand, ProgramDTO>
{
    private readonly IApplicationUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    public CreateProgramCommandHandler(IApplicationUnitOfWork unitOfWork, ICacheService cache)
    {
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    public async Task<ProgramDTO> Handle(CreateProgramCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.Name))
            throw new ArgumentException("Program name is required.");
        if (command.Courses is null || command.Courses.Count == 0)
            throw new ArgumentException("At least one course is required.");

        var name = command.Name.Trim();
        if (await _unitOfWork.TrainingProgramRepository.NameExistsAsync(name, null, cancellationToken))
            throw new DuplicateDataException("Program name already exists.");

        var now = DateTimeOffset.UtcNow;
        var program = new TrainingProgram
        {
            Id = IdentityGenerator.NewSequentialGuid(),
            Name = name,
            Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim(),
            StartDate = command.StartDate,
            EndDate = command.EndDate,
            IsActive = command.IsActive,
            CreatedAt = now
        };

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in command.Courses)
        {
            var courseName = (c.CourseName ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(courseName))
                throw new ArgumentException("Course name is required.");
            if (c.Fee < 0)
                throw new ArgumentException("Course fee cannot be negative.");
            if (!seen.Add(courseName))
                throw new ArgumentException($"Duplicate course '{courseName}' in request.");

            var course = await _unitOfWork.CourseRepository.GetByNameAsync(courseName, cancellationToken);
            if (course is null)
            {
                course = new Course
                {
                    Id = IdentityGenerator.NewSequentialGuid(),
                    Name = courseName,
                    Description = string.IsNullOrWhiteSpace(c.Description) ? null : c.Description.Trim(),
                    Fee = c.Fee,
                    IsActive = true,
                    CreatedAt = now
                };
                await _unitOfWork.CourseRepository.AddAsync(course, cancellationToken);
            }

            program.ProgramCourses.Add(new ProgramCourse
            {
                Id = IdentityGenerator.NewSequentialGuid(),
                ProgramId = program.Id,
                CourseId = course.Id,
                CreatedAt = now
            });
        }

        await _unitOfWork.TrainingProgramRepository.AddAsync(program, cancellationToken);
        await _unitOfWork.SaveAsync(cancellationToken);
        await _cache.TryRemoveAsync(CacheKeys.ProgramsAll, cancellationToken);

        var created = await _unitOfWork.TrainingProgramRepository.GetByIdWithCoursesAsync(program.Id, cancellationToken);
        return Map(created!);
    }

    private static ProgramDTO Map(TrainingProgram p)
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

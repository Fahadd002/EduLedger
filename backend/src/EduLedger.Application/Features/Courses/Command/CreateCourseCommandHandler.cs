using Cortex.Mediator.Commands;
using EduLedger.Application.Contracts;
using EduLedger.Application.Exceptions;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using EduLedger.Domain.Utilities;

namespace EduLedger.Application.Features.Courses.Command;

public class CreateCourseCommandHandler : ICommandHandler<CreateCourseCommand, ProgramCourseDTO>
{
    private readonly IApplicationUnitOfWork _unitOfWork;

    public CreateCourseCommandHandler(IApplicationUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ProgramCourseDTO> Handle(CreateCourseCommand command, CancellationToken cancellationToken)
    {
        var name = (command.CourseName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Course name is required.");
        if (command.Fee < 0) throw new ArgumentException("Course fee cannot be negative.");

        var existing = await _unitOfWork.CourseRepository.GetByNameAsync(name, cancellationToken);
        if (existing is not null) throw new DuplicateDataException("Course name already exists.");

        var course = new Course
        {
            Id = IdentityGenerator.NewSequentialGuid(),
            Name = name,
            Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim(),
            Fee = command.Fee,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await _unitOfWork.CourseRepository.AddAsync(course, cancellationToken);
        await _unitOfWork.SaveAsync(cancellationToken);

        return new ProgramCourseDTO
        {
            CourseId = course.Id,
            CourseName = course.Name,
            Description = course.Description,
            Fee = course.Fee,
            IsActive = course.IsActive
        };
    }
}

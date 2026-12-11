using Cortex.Mediator.Commands;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Application.Exceptions;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Courses.Command;

public class UpdateCourseFeeCommandHandler : ICommandHandler<UpdateCourseFeeCommand, ProgramCourseDTO>
{
    private readonly IApplicationUnitOfWork _uow;
    private readonly ICacheService _cache;

    public UpdateCourseFeeCommandHandler(IApplicationUnitOfWork uow, ICacheService cache)
    {
        _uow = uow;
        _cache = cache;
    }

    public async Task<ProgramCourseDTO> Handle(UpdateCourseFeeCommand command, CancellationToken cancellationToken)
    {
        if (command.Fee < 0) throw new ArgumentException("Fee cannot be negative.");
        var course = await _uow.CourseRepository.GetByIdAsync(command.CourseId, cancellationToken);
        if (course is null) throw new NotFoundException("Course not found.");

        course.Fee = command.Fee;
        course.UpdatedAt = DateTimeOffset.UtcNow;
        _uow.CourseRepository.Edit(course);
        await _uow.SaveAsync(cancellationToken);
        await _cache.TryRemoveAsync(CacheKeys.ProgramsAll, cancellationToken);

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

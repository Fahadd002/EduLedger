using Cortex.Mediator.Commands;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Application.Exceptions;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Courses.Command;

public class UpdateCourseFeeCommandHandler : ICommandHandler<UpdateCourseFeeCommand, ProgramCourseDTO>
{
    private readonly IApplicationUnitOfWork _unitOfWork;
    private readonly ICacheService _cache;

    public UpdateCourseFeeCommandHandler(IApplicationUnitOfWork unitOfWork, ICacheService cache)
    {
        _unitOfWork = unitOfWork;
        _cache = cache;
    }

    public async Task<ProgramCourseDTO> Handle(UpdateCourseFeeCommand command, CancellationToken cancellationToken)
    {
        if (command.Fee < 0) throw new ArgumentException("Fee cannot be negative.");
        var course = await _unitOfWork.CourseRepository.GetByIdAsync(command.CourseId, cancellationToken);
        if (course is null) throw new NotFoundException("Course not found.");

        course.Fee = command.Fee;
        course.UpdatedAt = DateTimeOffset.UtcNow;
        _unitOfWork.CourseRepository.Edit(course);
        await _unitOfWork.SaveAsync(cancellationToken);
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

using Cortex.Mediator.Queries;
using EduLedger.Application.Contracts;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Courses.Query;

public class GetCoursesQueryHandler : IQueryHandler<GetCoursesQuery, IList<ProgramCourseDTO>>
{
    private readonly IApplicationUnitOfWork _unitOfWork;

    public GetCoursesQueryHandler(IApplicationUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IList<ProgramCourseDTO>> Handle(GetCoursesQuery query, CancellationToken cancellationToken)
    {
        var courses = await _unitOfWork.CourseRepository.GetAllAsync(cancellationToken);
        return courses
            .OrderBy(x => x.Name)
            .Select(course => new ProgramCourseDTO
            {
                CourseId = course.Id,
                CourseName = course.Name,
                Description = course.Description,
                Fee = course.Fee,
                IsActive = course.IsActive
            })
            .ToList();
    }
}

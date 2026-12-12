using Cortex.Mediator.Queries;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Courses.Query;

public class GetCoursesQuery : IQuery<IList<ProgramCourseDTO>>
{
}

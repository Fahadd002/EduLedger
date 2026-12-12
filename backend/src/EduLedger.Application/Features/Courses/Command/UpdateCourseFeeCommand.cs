using Cortex.Mediator.Commands;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Courses.Command;

public class UpdateCourseFeeCommand : ICommand<ProgramCourseDTO>
{
    public Guid CourseId { get; set; }
    public long Fee { get; set; }
}

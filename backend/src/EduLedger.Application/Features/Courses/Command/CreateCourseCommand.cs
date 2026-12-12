using Cortex.Mediator.Commands;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Courses.Command;

public class CreateCourseCommand : ICommand<ProgramCourseDTO>
{
    public string CourseName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long Fee { get; set; }
}

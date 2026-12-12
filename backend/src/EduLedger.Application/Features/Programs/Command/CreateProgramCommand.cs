using Cortex.Mediator.Commands;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Programs.Command;

public class CreateProgramCommand : ICommand<ProgramDTO>
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool IsActive { get; set; } = true;
    public IList<ProgramCourseInputDTO> Courses { get; set; } = new List<ProgramCourseInputDTO>();
}

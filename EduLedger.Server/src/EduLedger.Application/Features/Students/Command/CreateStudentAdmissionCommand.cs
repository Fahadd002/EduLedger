using Cortex.Mediator.Commands;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Students.Command;

public class CreateStudentAdmissionCommand : ICommand<StudentDetailsDTO>
{
    public string FullName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public Guid BranchId { get; set; }
    public Guid ProgramId { get; set; }
    public IList<Guid> CourseIds { get; set; } = new List<Guid>();
    public decimal DiscountPercent { get; set; }
    public DateTimeOffset? EnrolledAt { get; set; }
}

using Cortex.Mediator.Queries;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Students.Query;

public class GetStudentDetailsQuery : IQuery<StudentDetailsDTO?>
{
    public Guid StudentId { get; set; }
}

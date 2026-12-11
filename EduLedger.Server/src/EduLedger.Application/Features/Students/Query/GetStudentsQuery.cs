using Cortex.Mediator.Queries;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Students.Query;

public class GetStudentsQuery : IQuery<IList<StudentListItemDTO>>
{
    public string? Name { get; set; }
    public string? Mobile { get; set; }
}

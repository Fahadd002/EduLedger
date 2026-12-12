using Cortex.Mediator.Queries;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Students.Query;

public class GetStudentsQuery : IQuery<(IList<StudentListItemDTO> Items, int Total, int TotalDisplay)>
{
    public string? Name { get; set; }
    public string? Mobile { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

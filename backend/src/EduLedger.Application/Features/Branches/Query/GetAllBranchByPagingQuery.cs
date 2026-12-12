using EduLedger.Domain.DTOs;
using Cortex.Mediator.Queries;

namespace EduLedger.Application.Features.Branches.Query;

public class GetAllBranchByPagingQuery : IQuery<(IList<PagedBranchListDTO>, int, int)>
{
    public int PageIndex { get; set; }
    public int PageSize { get; set; }
    public string? SearchText { get; set; }
    public string? SortText { get; set; }
}
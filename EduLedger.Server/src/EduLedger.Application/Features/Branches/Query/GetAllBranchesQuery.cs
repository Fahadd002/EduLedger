using Cortex.Mediator.Queries;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Branches.Query;

public class GetAllBranchesQuery : IQuery<IList<PagedBranchListDTO>>
{
}

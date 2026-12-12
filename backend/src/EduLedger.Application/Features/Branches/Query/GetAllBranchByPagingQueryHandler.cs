using EduLedger.Application.Contracts;
using EduLedger.Domain.DTOs;
using Cortex.Mediator.Queries;

namespace EduLedger.Application.Features.Branches.Query;

public class GetAllBranchByPagingQueryHandler : IQueryHandler<GetAllBranchByPagingQuery, (IList<PagedBranchListDTO>, int, int)>
{
    private readonly IApplicationUnitOfWork _applicationUnitOfWork;

    public GetAllBranchByPagingQueryHandler(IApplicationUnitOfWork applicationUnitOfWork)
    {
        _applicationUnitOfWork = applicationUnitOfWork;
    }

    public async Task<(IList<PagedBranchListDTO>, int, int)> Handle(GetAllBranchByPagingQuery query, CancellationToken cancellationToken)
    {
        return await _applicationUnitOfWork.BranchRepository.GetPagedBranches(query, cancellationToken);
    }
}
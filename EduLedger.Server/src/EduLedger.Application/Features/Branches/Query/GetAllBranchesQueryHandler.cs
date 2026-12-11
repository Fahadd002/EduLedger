using Cortex.Mediator.Queries;
using EduLedger.Application.Contracts;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Branches.Query;

public class GetAllBranchesQueryHandler : IQueryHandler<GetAllBranchesQuery, IList<PagedBranchListDTO>>
{
    private readonly IApplicationUnitOfWork _applicationUnitOfWork;

    public GetAllBranchesQueryHandler(IApplicationUnitOfWork applicationUnitOfWork)
    {
        _applicationUnitOfWork = applicationUnitOfWork;
    }

    public async Task<IList<PagedBranchListDTO>> Handle(GetAllBranchesQuery query, CancellationToken cancellationToken)
    {
        return await _applicationUnitOfWork.BranchRepository.GetAllBranches(cancellationToken);
    }
}

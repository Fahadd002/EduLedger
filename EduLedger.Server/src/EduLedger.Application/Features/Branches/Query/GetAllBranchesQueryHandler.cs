using Cortex.Mediator.Queries;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Branches.Query;

public class GetAllBranchesQueryHandler : IQueryHandler<GetAllBranchesQuery, IList<PagedBranchListDTO>>
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);
    private readonly IApplicationUnitOfWork _applicationUnitOfWork;
    private readonly ICacheService _cache;

    public GetAllBranchesQueryHandler(IApplicationUnitOfWork applicationUnitOfWork, ICacheService cache)
    {
        _applicationUnitOfWork = applicationUnitOfWork;
        _cache = cache;
    }

    public async Task<IList<PagedBranchListDTO>> Handle(GetAllBranchesQuery query, CancellationToken cancellationToken)
    {
        var cached = await _cache.TryGetAsync<List<PagedBranchListDTO>>(CacheKeys.BranchesAll, cancellationToken);
        if (cached.Value is not null) return cached.Value;

        var items = (await _applicationUnitOfWork.BranchRepository.GetAllBranches(cancellationToken)).ToList();
        await _cache.TrySetAsync(CacheKeys.BranchesAll, items, CacheTtl, cancellationToken);
        return items;
    }
}

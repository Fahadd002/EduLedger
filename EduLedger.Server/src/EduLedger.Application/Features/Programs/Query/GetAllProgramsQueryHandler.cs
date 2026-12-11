using Cortex.Mediator.Queries;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Programs.Query;

public class GetAllProgramsQueryHandler : IQueryHandler<GetAllProgramsQuery, IList<ProgramDTO>>
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);
    private readonly IApplicationUnitOfWork _uow;
    private readonly ICacheService _cache;

    public GetAllProgramsQueryHandler(IApplicationUnitOfWork uow, ICacheService cache)
    {
        _uow = uow;
        _cache = cache;
    }

    public async Task<IList<ProgramDTO>> Handle(GetAllProgramsQuery query, CancellationToken cancellationToken)
    {
        var cached = await _cache.TryGetAsync<List<ProgramDTO>>(CacheKeys.ProgramsAll, cancellationToken);
        if (cached.Value is not null) return cached.Value;

        var items = (await _uow.TrainingProgramRepository.GetAllWithCoursesAsync(cancellationToken)).ToList();
        await _cache.TrySetAsync(CacheKeys.ProgramsAll, items, CacheTtl, cancellationToken);
        return items;
    }
}

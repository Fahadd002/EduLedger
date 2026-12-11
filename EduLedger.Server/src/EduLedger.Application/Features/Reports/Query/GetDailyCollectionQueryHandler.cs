using Cortex.Mediator.Queries;
using EduLedger.Application.Contracts;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Reports.Query;

public class GetDailyCollectionQueryHandler : IQueryHandler<GetDailyCollectionQuery, DailyCollectionReportDTO?>
{
    private readonly IApplicationUnitOfWork _uow;
    public GetDailyCollectionQueryHandler(IApplicationUnitOfWork uow) { _uow = uow; }

    public async Task<DailyCollectionReportDTO?> Handle(GetDailyCollectionQuery query, CancellationToken cancellationToken)
    {
        return await _uow.ReportRepository.GetDailyCollectionAsync(query.BranchId, query.Date, cancellationToken);
    }
}

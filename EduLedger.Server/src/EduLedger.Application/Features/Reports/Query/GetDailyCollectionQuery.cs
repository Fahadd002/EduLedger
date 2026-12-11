using Cortex.Mediator.Queries;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Reports.Query;

public class GetDailyCollectionQuery : IQuery<DailyCollectionReportDTO?>
{
    public Guid BranchId { get; set; }
    public DateOnly Date { get; set; }
}

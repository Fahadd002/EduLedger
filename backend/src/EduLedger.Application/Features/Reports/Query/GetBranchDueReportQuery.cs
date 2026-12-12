using Cortex.Mediator.Queries;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Reports.Query;

public class GetBranchDueReportQuery : IQuery<BranchDueReportDTO?>
{
    public Guid BranchId { get; set; }
}

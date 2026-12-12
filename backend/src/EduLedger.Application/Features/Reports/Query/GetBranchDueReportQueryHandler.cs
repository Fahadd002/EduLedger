using Cortex.Mediator.Queries;
using EduLedger.Application.Contracts;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Reports.Query;

public class GetBranchDueReportQueryHandler : IQueryHandler<GetBranchDueReportQuery, BranchDueReportDTO?>
{
    private readonly IApplicationUnitOfWork _unitOfWork;

    public GetBranchDueReportQueryHandler(IApplicationUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<BranchDueReportDTO?> Handle(GetBranchDueReportQuery query, CancellationToken cancellationToken)
    {
        return await _unitOfWork.ReportRepository.GetBranchDueReportAsync(query.BranchId, cancellationToken);
    }
}

using Cortex.Mediator;
using EduLedger.Application.Features.Reports.Query;
using EduLedger.Domain.Common.Models;
using EduLedger.Domain.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace EduLedger.API.Controllers;

[ApiController]
[Route("api/branches")]
public class BranchCollectionsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<BranchCollectionsController> _logger;

    public BranchCollectionsController(IMediator mediator, ILogger<BranchCollectionsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpGet("{branchId:guid}/collections")]
    public async Task<IActionResult> GetDailyCollection([FromRoute] Guid branchId, [FromQuery] string date, CancellationToken cancellationToken)
    {
        try
        {
            if (!DateOnly.TryParse(date, out var parsedDate))
                return BadRequest(ApiResponse<object>.Failure("Invalid date. Use YYYY-MM-DD.", StatusCodes.Status400BadRequest));

            var result = await _mediator.SendQueryAsync<GetDailyCollectionQuery, DailyCollectionReportDTO?>(new GetDailyCollectionQuery
            {
                BranchId = branchId,
                Date = parsedDate
            }, cancellationToken);

            if (result is null)
                return NotFound(ApiResponse<object>.Failure("Branch not found.", StatusCodes.Status404NotFound));

            return Ok(ApiResponse<DailyCollectionReportDTO>.Success(result, "Daily collection report retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get daily collection report. BranchId: {BranchId}, Date: {Date}", branchId, date);
            throw;
        }
    }
}

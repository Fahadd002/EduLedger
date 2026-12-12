using Cortex.Mediator;
using EduLedger.Application.Features.Branches.Command;
using EduLedger.Application.Features.Branches.Query;
using EduLedger.Application.Features.Reports.Query;
using EduLedger.Domain.Common.Models;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace EduLedger.API.Controllers;

[ApiController]
[Route("branches")]
public class BranchesController : ControllerBase
{
    private readonly ILogger<BranchesController> _logger;
    private readonly IMediator _mediator;

    public BranchesController(ILogger<BranchesController> logger, IMediator mediator)
    {
        _logger = logger;
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] BranchAddCommand command, CancellationToken cancellationToken)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ApiResponse<Guid>.Failure("Please provide valid branch information.", StatusCodes.Status400BadRequest));

            var result = await _mediator.SendCommandAsync(command, cancellationToken);
            return StatusCode(StatusCodes.Status201Created,
                ApiResponse<Guid>.Success(result.Id, "Branch created successfully.", StatusCodes.Status201Created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create branch.");
            throw;
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        try
        {
            var items = await _mediator.SendQueryAsync<GetAllBranchesQuery, IList<PagedBranchListDTO>>(
                new GetAllBranchesQuery(), cancellationToken);

            return Ok(ApiResponse<IList<PagedBranchListDTO>>.Success(
                data: items,
                message: "Get branches successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get branch list.");
            throw;
        }
    }

    [HttpGet("paged")]
    public async Task<IActionResult> GetPaged([FromQuery] DataTables model, CancellationToken cancellationToken)
    {
        try
        {
            var query = new GetAllBranchByPagingQuery
            {
                PageIndex = model.PageIndex,
                PageSize = model.PageSize,
                SearchText = string.IsNullOrWhiteSpace(model.Search?.Value) ? null : model.Search.Value.Value.Trim(),
                SortText = model.FormatSortExpression(nameof(PagedBranchListDTO.BranchNumber), nameof(PagedBranchListDTO.Code), nameof(PagedBranchListDTO.Name), nameof(PagedBranchListDTO.Address))
            };

            var (items, total, totalDisplay) = await _mediator.SendQueryAsync<GetAllBranchByPagingQuery, (IList<PagedBranchListDTO>, int, int)>(query, cancellationToken);

            return Ok(ApiResponse<IList<PagedBranchListDTO>>.Success(data: items,
                message: "Get branches successfully.",
                meta: model.GetMeta(total, totalDisplay)));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get branch list.");
            throw;
        }
    }

    [HttpGet("{branchId:guid}/due-report")]
    public async Task<IActionResult> GetBranchDueReport([FromRoute] Guid branchId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.SendQueryAsync<GetBranchDueReportQuery, BranchDueReportDTO?>(
                new GetBranchDueReportQuery { BranchId = branchId }, cancellationToken);

            if (result is null)
                return NotFound(ApiResponse<object>.Failure("Branch not found.", StatusCodes.Status404NotFound));

            return Ok(ApiResponse<BranchDueReportDTO>.Success(result, "Branch due report retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get branch due report. BranchId: {BranchId}", branchId);
            throw;
        }
    }
}

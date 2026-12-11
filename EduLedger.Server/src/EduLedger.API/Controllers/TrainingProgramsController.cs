using Cortex.Mediator;
using EduLedger.Application.Features.Programs.Command;
using EduLedger.Application.Features.Programs.Query;
using EduLedger.Domain.Common.Models;
using EduLedger.Domain.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace EduLedger.API.Controllers;

[ApiController]
[Route("api/programs")]
public class TrainingProgramsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<TrainingProgramsController> _logger;

    public TrainingProgramsController(IMediator mediator, ILogger<TrainingProgramsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateProgramCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.SendCommandAsync<CreateProgramCommand, ProgramDTO>(command, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<ProgramDTO>.Success(result, "Program created successfully.", StatusCodes.Status201Created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create program.");
            throw;
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.SendQueryAsync<GetAllProgramsQuery, IList<ProgramDTO>>(new GetAllProgramsQuery(), cancellationToken);
            return Ok(ApiResponse<IList<ProgramDTO>>.Success(result, "Programs retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get programs.");
            throw;
        }
    }
}

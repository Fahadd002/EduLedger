using Cortex.Mediator;
using EduLedger.Application.Features.Courses.Command;
using EduLedger.Application.Features.Courses.Query;
using EduLedger.Domain.Common.Models;
using EduLedger.Domain.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace EduLedger.API.Controllers;

[ApiController]
[Route("courses")]
public class CoursesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<CoursesController> _logger;

    public CoursesController(IMediator mediator, ILogger<CoursesController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.SendQueryAsync<GetCoursesQuery, IList<ProgramCourseDTO>>(new GetCoursesQuery(), cancellationToken);
            return Ok(ApiResponse<IList<ProgramCourseDTO>>.Success(result, "Courses retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get courses.");
            throw;
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCourseRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var command = new CreateCourseCommand
            {
                CourseName = request.CourseName,
                Description = request.Description,
                Fee = request.Fee
            };
            var result = await _mediator.SendCommandAsync<CreateCourseCommand, ProgramCourseDTO>(command, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<ProgramCourseDTO>.Success(result, "Course created successfully.", StatusCodes.Status201Created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create course. Name: {CourseName}", request.CourseName);
            throw;
        }
    }

    [HttpPatch("{courseId:guid}")]
    public async Task<IActionResult> UpdateFee([FromRoute] Guid courseId, [FromBody] UpdateCourseFeeRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var command = new UpdateCourseFeeCommand { CourseId = courseId, Fee = request.Fee };
            var result = await _mediator.SendCommandAsync<UpdateCourseFeeCommand, ProgramCourseDTO>(command, cancellationToken);
            return Ok(ApiResponse<ProgramCourseDTO>.Success(result, "Course fee updated successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update course fee. CourseId: {CourseId}", courseId);
            throw;
        }
    }
}

public class CreateCourseRequest
{
    public string CourseName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long Fee { get; set; }
}

public class UpdateCourseFeeRequest
{
    public long Fee { get; set; }
}

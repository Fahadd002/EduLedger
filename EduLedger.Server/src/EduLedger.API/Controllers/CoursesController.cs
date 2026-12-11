using Cortex.Mediator;
using EduLedger.Application.Features.Courses.Command;
using EduLedger.Domain.Common.Models;
using EduLedger.Domain.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace EduLedger.API.Controllers;

[ApiController]
[Route("api/courses")]
public class CoursesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<CoursesController> _logger;

    public CoursesController(IMediator mediator, ILogger<CoursesController> logger)
    {
        _mediator = mediator;
        _logger = logger;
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

public class UpdateCourseFeeRequest
{
    public long Fee { get; set; }
}

using Cortex.Mediator;
using EduLedger.Application.Features.Students.Command;
using EduLedger.Application.Features.Students.Query;
using EduLedger.Application.Features.Payments.Command;
using EduLedger.Domain.Common.Models;
using EduLedger.Domain.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace EduLedger.API.Controllers;

[ApiController]
[Route("students")]
public class StudentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<StudentsController> _logger;

    public StudentsController(IMediator mediator, ILogger<StudentsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStudentAdmissionCommand command, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.SendCommandAsync<CreateStudentAdmissionCommand, StudentDetailsDTO>(command, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<StudentDetailsDTO>.Success(result, "Student admission created successfully.", StatusCodes.Status201Created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create student admission. Mobile: {Mobile}", command.Mobile);
            throw;
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? name, [FromQuery] string? mobile, [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 10, CancellationToken cancellationToken = default)
    {
        try
        {
            var query = new GetStudentsQuery { Name = name, Mobile = mobile, PageIndex = pageIndex < 1 ? 1 : pageIndex, PageSize = pageSize < 1 ? 10 : pageSize };
            var (items, total, totalDisplay) = await _mediator.SendQueryAsync<GetStudentsQuery, (IList<StudentListItemDTO> Items, int Total, int TotalDisplay)>(query, cancellationToken);
            return Ok(ApiResponse<IList<StudentListItemDTO>>.Success(items, "Students retrieved successfully.", meta: new { pageIndex = query.PageIndex, pageSize = query.PageSize, total, totalDisplay }));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get students. Name: {Name}, Mobile: {Mobile}", name, mobile);
            throw;
        }
    }

    [HttpGet("{studentId:guid}")]
    public async Task<IActionResult> GetById([FromRoute] Guid studentId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _mediator.SendQueryAsync<GetStudentDetailsQuery, StudentDetailsDTO?>(new GetStudentDetailsQuery { StudentId = studentId }, cancellationToken);
            if (result is null)
                return NotFound(ApiResponse<object>.Failure("Student not found.", StatusCodes.Status404NotFound));

            return Ok(ApiResponse<StudentDetailsDTO>.Success(result, "Student details retrieved successfully."));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get student details. StudentId: {StudentId}", studentId);
            throw;
        }
    }

    [HttpPost("{studentId:guid}/payments")]
    public async Task<IActionResult> AddPayment(
        [FromRoute] Guid studentId,
        [FromBody] CreatePaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = new CreatePaymentCommand
            {
                StudentId = studentId,
                ReceivingBranchId = request.ReceivingBranchId,
                Amount = request.Amount,
                ReceivedAt = request.ReceivedAt,
                IdempotencyKey = idempotencyKey
            };
            var result = await _mediator.SendCommandAsync<CreatePaymentCommand, PaymentResultDTO>(command, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<PaymentResultDTO>.Success(result, "Payment collected successfully.", StatusCodes.Status201Created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to collect payment. StudentId: {StudentId}", studentId);
            throw;
        }
    }
}

public class CreatePaymentRequest
{
    public Guid ReceivingBranchId { get; set; }
    public long Amount { get; set; }
    public DateTimeOffset? ReceivedAt { get; set; }
}

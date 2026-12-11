using Cortex.Mediator;
using EduLedger.Application.Features.Payments.Command;
using EduLedger.Domain.Common.Models;
using EduLedger.Domain.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace EduLedger.API.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(IMediator mediator, ILogger<PaymentsController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    [HttpPost("{paymentId:guid}/reversal")]
    public async Task<IActionResult> Reverse(
        [FromRoute] Guid paymentId,
        [FromBody] ReversePaymentRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = new ReversePaymentCommand
            {
                PaymentId = paymentId,
                Reason = request.Reason,
                ReversedAt = request.ReversedAt,
                IdempotencyKey = idempotencyKey
            };
            var result = await _mediator.SendCommandAsync<ReversePaymentCommand, PaymentReversalResultDTO>(command, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, ApiResponse<PaymentReversalResultDTO>.Success(result, "Payment reversed successfully.", StatusCodes.Status201Created));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reverse payment. PaymentId: {PaymentId}", paymentId);
            throw;
        }
    }
}

public class ReversePaymentRequest
{
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset? ReversedAt { get; set; }
}

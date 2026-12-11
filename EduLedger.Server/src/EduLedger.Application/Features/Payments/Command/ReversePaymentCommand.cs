using Cortex.Mediator.Commands;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Payments.Command;

public class ReversePaymentCommand : ICommand<PaymentReversalResultDTO>
{
    public Guid PaymentId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset? ReversedAt { get; set; }
    public string? IdempotencyKey { get; set; }
}

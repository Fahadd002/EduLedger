using Cortex.Mediator.Commands;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Payments.Command;

public class CreatePaymentCommand : ICommand<PaymentResultDTO>
{
    public Guid StudentId { get; set; }
    public Guid ReceivingBranchId { get; set; }
    public long Amount { get; set; }
    public DateTimeOffset? ReceivedAt { get; set; }
    public string? IdempotencyKey { get; set; }
}

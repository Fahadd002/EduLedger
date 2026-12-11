namespace EduLedger.Domain.DTOs;

public class PaymentResultDTO
{
    public Guid PaymentId { get; set; }
    public Guid EnrollmentId { get; set; }
    public Guid ReceivingBranchId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public long Amount { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public long TotalPayable { get; set; }
    public long TotalPaid { get; set; }
    public long CurrentDue { get; set; }
}

public class PaymentReversalResultDTO
{
    public Guid ReversalId { get; set; }
    public Guid PaymentId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset ReversedAt { get; set; }
    public Guid EnrollmentId { get; set; }
    public long TotalPayable { get; set; }
    public long TotalPaid { get; set; }
    public long CurrentDue { get; set; }
}

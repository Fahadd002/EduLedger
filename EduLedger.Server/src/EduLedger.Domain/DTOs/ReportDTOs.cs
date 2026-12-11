namespace EduLedger.Domain.DTOs;

public class CollectionPaymentItemDTO
{
    public Guid PaymentId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public long Amount { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public bool IsReversed { get; set; }
}

public class CollectionReversalItemDTO
{
    public Guid ReversalId { get; set; }
    public Guid PaymentId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public long Amount { get; set; }
    public DateTimeOffset ReversedAt { get; set; }
    public string Reason { get; set; } = string.Empty;
}

public class DailyCollectionReportDTO
{
    public Guid BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public long TotalCollection { get; set; }
    public long TotalReversal { get; set; }
    public long NetCollection { get; set; }
    public IList<CollectionPaymentItemDTO> Payments { get; set; } = new List<CollectionPaymentItemDTO>();
    public IList<CollectionReversalItemDTO> Reversals { get; set; } = new List<CollectionReversalItemDTO>();
}

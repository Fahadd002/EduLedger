namespace EduLedger.Domain.DTOs;

public class StudentListItemDTO
{
    public Guid StudentId { get; set; }
    public Guid EnrollmentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string ProgramName { get; set; } = string.Empty;
    public long TotalPayable { get; set; }
    public long TotalPaid { get; set; }
    public long CurrentDue { get; set; }
}

public class StudentCourseDTO
{
    public Guid CourseId { get; set; }
    public string CourseName { get; set; } = string.Empty;
    public long UnitFee { get; set; }
    public long DiscountAmount { get; set; }
    public long PayableAmount { get; set; }
}

public class PaymentHistoryDTO
{
    public Guid PaymentId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public long Amount { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public Guid ReceivingBranchId { get; set; }
    public string ReceivingBranchName { get; set; } = string.Empty;
    public bool IsReversed { get; set; }
    public string? ReversalReason { get; set; }
    public DateTimeOffset? ReversedAt { get; set; }
}

public class ReversalHistoryDTO
{
    public Guid ReversalId { get; set; }
    public Guid PaymentId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public long Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTimeOffset ReversedAt { get; set; }
    public Guid ReceivingBranchId { get; set; }
    public string ReceivingBranchName { get; set; } = string.Empty;
}

public class StudentDetailsDTO
{
    public Guid StudentId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public Guid EnrollmentId { get; set; }
    public Guid EnrollmentBranchId { get; set; }
    public string EnrollmentBranchName { get; set; } = string.Empty;
    public Guid ProgramId { get; set; }
    public string ProgramName { get; set; } = string.Empty;
    public decimal DiscountPercent { get; set; }
    public long TotalFee { get; set; }
    public long TotalDiscount { get; set; }
    public long TotalPayable { get; set; }
    public long TotalPayment { get; set; }
    public long CurrentDue { get; set; }
    public DateTimeOffset EnrolledAt { get; set; }
    public IList<StudentCourseDTO> Courses { get; set; } = new List<StudentCourseDTO>();
    public IList<PaymentHistoryDTO> PaymentHistory { get; set; } = new List<PaymentHistoryDTO>();
    public IList<ReversalHistoryDTO> ReversalHistory { get; set; } = new List<ReversalHistoryDTO>();
}

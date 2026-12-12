using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using EduLedger.Domain.Contracts;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Domain.Entities;

[Index(nameof(ReceiptNumber), IsUnique = true, Name = "uq_payments_receipt_number")]
[Index(nameof(EnrollmentId), Name = "ix_payments_enrollment_id")]
[Index(nameof(ReceivingBranchId), Name = "ix_payments_receiving_branch")]
[Index(nameof(ReceivedAt), Name = "ix_payments_received_at")]
[Index(nameof(ReceivingBranchId), nameof(ReceivedAt), Name = "ix_payments_branch_received_at")]
public class Payment : IAggregateRoot<Guid>
{
    [Key]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "EnrollmentId is required.")]
    public Guid EnrollmentId { get; set; }

    [Required(ErrorMessage = "ReceivingBranchId is required.")]
    public Guid ReceivingBranchId { get; set; }

    [Required(ErrorMessage = "ReceiptNumber is required.")]
    [StringLength(10, MinimumLength = 10, ErrorMessage = "ReceiptNumber must be exactly 10 characters.")]
    [Column(TypeName = "char(10)")]
    public string ReceiptNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Amount is required.")]
    public long Amount { get; set; }

    [Required(ErrorMessage = "ReceivedAt is required.")]
    public DateTimeOffset ReceivedAt { get; set; } = DateTimeOffset.UtcNow;

    [Required(ErrorMessage = "CreatedAt is required.")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [ForeignKey(nameof(EnrollmentId))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    [InverseProperty(nameof(Entities.Enrollment.Payments))]
    public Enrollment Enrollment { get; set; } = null!;

    [ForeignKey(nameof(ReceivingBranchId))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    [InverseProperty(nameof(Branch.ReceivedPayments))]
    public Branch ReceivingBranch { get; set; } = null!;

    [InverseProperty(nameof(PaymentReversal.Payment))]
    public PaymentReversal? Reversal { get; set; }
}

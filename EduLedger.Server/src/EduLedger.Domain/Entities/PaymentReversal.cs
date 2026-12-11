using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using EduLedger.Domain.Contracts;

namespace EduLedger.Domain.Entities;

[Index(nameof(PaymentId), IsUnique = true)]
[Index(nameof(ReversedAt), Name = "ix_payment_reversals_reversed_at")]
public class PaymentReversal : IAggregateRoot<Guid>
{
    [Key]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "PaymentId is required.")]
    public Guid PaymentId { get; set; }

    [Required(ErrorMessage = "Reason is required.")]
    [StringLength(500, ErrorMessage = "Reason cannot exceed 500 characters.")]
    public string Reason { get; set; } = string.Empty;

    [Required(ErrorMessage = "ReversedAt is required.")]
    public DateTimeOffset ReversedAt { get; set; } = DateTimeOffset.UtcNow;

    [Required(ErrorMessage = "CreatedAt is required.")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [ForeignKey(nameof(PaymentId))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    [InverseProperty(nameof(Entities.Payment.Reversal))]
    public Payment Payment { get; set; } = null!;
}

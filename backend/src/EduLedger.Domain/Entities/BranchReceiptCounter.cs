using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using EduLedger.Domain.Contracts;

namespace EduLedger.Domain.Entities;

public class BranchReceiptCounter
{
    [Key]
    public Guid BranchId { get; set; }

    [Required(ErrorMessage = "LastIssuedNumber is required.")]
    public long LastIssuedNumber { get; set; }

    [Required(ErrorMessage = "UpdatedAt is required.")]
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    [ForeignKey(nameof(BranchId))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    [InverseProperty(nameof(Entities.Branch.ReceiptCounter))]
    public Branch Branch { get; set; } = null!;
}

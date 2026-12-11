using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

using EduLedger.Domain.Contracts;

namespace EduLedger.Domain.Entities;

[Index(nameof(BranchNumber), IsUnique = true)]
[Index(nameof(Code), IsUnique = true)]
public class Branch : IAggregateRoot<Guid>
{
    [Key]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "BranchNumber is required.")]
    public short BranchNumber { get; set; }

    [Required(ErrorMessage = "Code is required.")]
    [StringLength(20, ErrorMessage = "Code cannot exceed 20 characters.")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(150, ErrorMessage = "Name cannot exceed 150 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(300, ErrorMessage = "Address cannot exceed 300 characters.")]
    public string? Address { get; set; }

    [Required(ErrorMessage = "IsActive is required.")]
    public bool IsActive { get; set; } = true;

    [Required(ErrorMessage = "CreatedAt is required.")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }

    [InverseProperty(nameof(BranchReceiptCounter.Branch))]
    public BranchReceiptCounter? ReceiptCounter { get; set; }

    [InverseProperty(nameof(Enrollment.Branch))]
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();

    [InverseProperty(nameof(Payment.ReceivingBranch))]
    public ICollection<Payment> ReceivedPayments { get; set; } = new List<Payment>();
}

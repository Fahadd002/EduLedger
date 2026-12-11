using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Domain.Entities;

[Index(nameof(Operation), Name = "ix_idempotency_operation")]
public class IdempotencyRecord
{
    [Key]
    [StringLength(128)]
    public string Key { get; set; } = string.Empty;

    [Required]
    [StringLength(64)]
    public string Operation { get; set; } = string.Empty;

    public string? ResponseJson { get; set; }

    [Required]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

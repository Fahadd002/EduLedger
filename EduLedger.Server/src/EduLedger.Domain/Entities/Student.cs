using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using EduLedger.Domain.Contracts;

namespace EduLedger.Domain.Entities;

[Index(nameof(Mobile), Name = "ix_students_mobile")]
[Index(nameof(FullName), Name = "ix_students_full_name")]
public class Student : IAggregateRoot<Guid>
{
    [Key]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "FullName is required.")]
    [StringLength(150, ErrorMessage = "FullName cannot exceed 150 characters.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mobile is required.")]
    [StringLength(20, ErrorMessage = "Mobile cannot exceed 20 characters.")]
    public string Mobile { get; set; } = string.Empty;

    [Required(ErrorMessage = "CreatedAt is required.")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }

    [InverseProperty(nameof(Enrollment.Student))]
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}

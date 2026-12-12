using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using EduLedger.Domain.Contracts;

namespace EduLedger.Domain.Entities;

[Index(nameof(Name), IsUnique = true)]
public class Course : IAggregateRoot<Guid>
{
    [Key]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(150, ErrorMessage = "Name cannot exceed 150 characters.")]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    [Required(ErrorMessage = "Fee is required.")]
    public long Fee { get; set; }

    [Required(ErrorMessage = "IsActive is required.")]
    public bool IsActive { get; set; } = true;

    [Required(ErrorMessage = "CreatedAt is required.")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }

    [InverseProperty(nameof(ProgramCourse.Course))]
    public ICollection<ProgramCourse> ProgramCourses { get; set; } = new List<ProgramCourse>();

    [InverseProperty(nameof(EnrollmentCourse.Course))]
    public ICollection<EnrollmentCourse> EnrollmentCourses { get; set; } = new List<EnrollmentCourse>();
}

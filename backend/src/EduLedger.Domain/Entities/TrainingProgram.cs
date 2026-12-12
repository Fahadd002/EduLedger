using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using EduLedger.Domain.Contracts;

namespace EduLedger.Domain.Entities;

[Index(nameof(Name))]
public class TrainingProgram : IAggregateRoot<Guid>
{
    [Key]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(200, ErrorMessage = "Name cannot exceed 200 characters.")]
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    [Required(ErrorMessage = "IsActive is required.")]
    public bool IsActive { get; set; } = true;

    [Required(ErrorMessage = "CreatedAt is required.")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; set; }

    [InverseProperty(nameof(ProgramCourse.Program))]
    public ICollection<ProgramCourse> ProgramCourses { get; set; } = new List<ProgramCourse>();

    [InverseProperty(nameof(Enrollment.Program))]
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
}

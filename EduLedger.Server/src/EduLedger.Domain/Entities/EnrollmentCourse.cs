using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using EduLedger.Domain.Contracts;

namespace EduLedger.Domain.Entities;

[Index(nameof(EnrollmentId), nameof(CourseId), IsUnique = true, Name = "uq_enrollment_courses")]
[Index(nameof(EnrollmentId), Name = "ix_enrollment_courses_enrollment_id")]
public class EnrollmentCourse : IAggregateRoot<Guid>
{
    [Key]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "EnrollmentId is required.")]
    public Guid EnrollmentId { get; set; }

    [Required(ErrorMessage = "CourseId is required.")]
    public Guid CourseId { get; set; }

    [Required(ErrorMessage = "CourseNameSnapshot is required.")]
    [StringLength(150, ErrorMessage = "CourseNameSnapshot cannot exceed 150 characters.")]
    public string CourseNameSnapshot { get; set; } = string.Empty;

    [Required(ErrorMessage = "UnitFee is required.")]
    public long UnitFee { get; set; }

    [Required(ErrorMessage = "DiscountAmount is required.")]
    public long DiscountAmount { get; set; }

    [Required(ErrorMessage = "PayableAmount is required.")]
    public long PayableAmount { get; set; }

    [Required(ErrorMessage = "CreatedAt is required.")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [ForeignKey(nameof(EnrollmentId))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    [InverseProperty(nameof(Entities.Enrollment.EnrollmentCourses))]
    public Enrollment Enrollment { get; set; } = null!;

    [ForeignKey(nameof(CourseId))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    [InverseProperty(nameof(Entities.Course.EnrollmentCourses))]
    public Course Course { get; set; } = null!;
}

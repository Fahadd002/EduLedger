using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using EduLedger.Domain.Contracts;

namespace EduLedger.Domain.Entities;

[Index(nameof(StudentId), Name = "ix_enrollments_student_id")]
[Index(nameof(BranchId), Name = "ix_enrollments_branch_id")]
[Index(nameof(ProgramId), Name = "ix_enrollments_program_id")]
public class Enrollment : IAggregateRoot<Guid>
{
    [Key]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "StudentId is required.")]
    public Guid StudentId { get; set; }

    [Required(ErrorMessage = "BranchId is required.")]
    public Guid BranchId { get; set; }

    [Required(ErrorMessage = "ProgramId is required.")]
    public Guid ProgramId { get; set; }

    [Required(ErrorMessage = "DiscountPercent is required.")]
    [Column(TypeName = "numeric(5,2)")]
    public decimal DiscountPercent { get; set; }

    [Required(ErrorMessage = "TotalFee is required.")]
    public long TotalFee { get; set; }

    [Required(ErrorMessage = "TotalDiscount is required.")]
    public long TotalDiscount { get; set; }

    [Required(ErrorMessage = "TotalPayable is required.")]
    public long TotalPayable { get; set; }

    [Required(ErrorMessage = "EnrolledAt is required.")]
    public DateTimeOffset EnrolledAt { get; set; } = DateTimeOffset.UtcNow;

    [Required(ErrorMessage = "CreatedAt is required.")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [ForeignKey(nameof(StudentId))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    [InverseProperty(nameof(Entities.Student.Enrollments))]
    public Student Student { get; set; } = null!;

    [ForeignKey(nameof(BranchId))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    [InverseProperty(nameof(Entities.Branch.Enrollments))]
    public Branch Branch { get; set; } = null!;

    [ForeignKey(nameof(ProgramId))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    [InverseProperty(nameof(TrainingProgram.Enrollments))]
    public TrainingProgram Program { get; set; } = null!;

    [InverseProperty(nameof(EnrollmentCourse.Enrollment))]
    public ICollection<EnrollmentCourse> EnrollmentCourses { get; set; } = new List<EnrollmentCourse>();

    [InverseProperty(nameof(Payment.Enrollment))]
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using EduLedger.Domain.Contracts;

namespace EduLedger.Domain.Entities;

[Index(nameof(ProgramId), nameof(CourseId), IsUnique = true, Name = "uq_program_courses")]
[Index(nameof(ProgramId), Name = "ix_program_courses_program_id")]
[Index(nameof(CourseId), Name = "ix_program_courses_course_id")]
public class ProgramCourse : IAggregateRoot<Guid>
{
    [Key]
    public Guid Id { get; set; }

    [Required(ErrorMessage = "ProgramId is required.")]
    public Guid ProgramId { get; set; }

    [Required(ErrorMessage = "CourseId is required.")]
    public Guid CourseId { get; set; }

    [Required(ErrorMessage = "CreatedAt is required.")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [ForeignKey(nameof(ProgramId))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    [InverseProperty(nameof(TrainingProgram.ProgramCourses))]
    public TrainingProgram Program { get; set; } = null!;

    [ForeignKey(nameof(CourseId))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    [InverseProperty(nameof(Course.ProgramCourses))]
    public Course Course { get; set; } = null!;
}

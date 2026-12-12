using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<SeriLog> SeriLogs { get; set; }
    public DbSet<Branch> Branches { get; set; }
    public DbSet<TrainingProgram> TrainingPrograms { get; set; }
    public DbSet<Course> Courses { get; set; }
    public DbSet<ProgramCourse> ProgramCourses { get; set; }
    public DbSet<Student> Students { get; set; }
    public DbSet<Enrollment> Enrollments { get; set; }
    public DbSet<EnrollmentCourse> EnrollmentCourses { get; set; }
    public DbSet<BranchReceiptCounter> BranchReceiptCounters { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<PaymentReversal> PaymentReversals { get; set; }
    public DbSet<IdempotencyRecord> IdempotencyRecords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
        SeedData.Seed(modelBuilder);
    }
}
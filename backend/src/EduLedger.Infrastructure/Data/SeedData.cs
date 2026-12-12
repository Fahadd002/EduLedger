using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data;

public static class SeedData
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid MainBranchId = Guid.Parse("a32e38d1-fae4-41c9-b915-859a59f72a01");
    private static readonly Guid ComputerFundamentalsCourseId = Guid.Parse("a32e38d1-fae4-41c9-b915-859a59f72a02");
    private static readonly Guid OfficeApplicationsCourseId = Guid.Parse("a32e38d1-fae4-41c9-b915-859a59f72a03");
    private static readonly Guid ComputerOfficeProgramId = Guid.Parse("a32e38d1-fae4-41c9-b915-859a59f72a04");
    private static readonly Guid ComputerFundamentalsProgramCourseId = Guid.Parse("a32e38d1-fae4-41c9-b915-859a59f72a05");
    private static readonly Guid OfficeApplicationsProgramCourseId = Guid.Parse("a32e38d1-fae4-41c9-b915-859a59f72a06");

    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Branch>().HasData(new Branch
        {
            Id = MainBranchId,
            BranchNumber = 1,
            Code = "MAIN",
            Name = "Main Branch",
            IsActive = true,
            CreatedAt = CreatedAt
        });

        modelBuilder.Entity<BranchReceiptCounter>().HasData(new BranchReceiptCounter
        {
            BranchId = MainBranchId,
            LastIssuedNumber = 0,
            UpdatedAt = CreatedAt
        });

        modelBuilder.Entity<Course>().HasData(
            new Course
            {
                Id = ComputerFundamentalsCourseId,
                Name = "Computer Fundamentals",
                Description = "Introduction to computer hardware, software, and basic digital skills.",
                Fee = 5000,
                IsActive = true,
                CreatedAt = CreatedAt
            },
            new Course
            {
                Id = OfficeApplicationsCourseId,
                Name = "Office Applications",
                Description = "Practical skills using common office productivity applications.",
                Fee = 8000,
                IsActive = true,
                CreatedAt = CreatedAt
            });

        modelBuilder.Entity<TrainingProgram>().HasData(new TrainingProgram
        {
            Id = ComputerOfficeProgramId,
            Name = "Computer Office Applications",
            Description = "A foundation program in computer and office application skills.",
            IsActive = true,
            CreatedAt = CreatedAt
        });

        modelBuilder.Entity<ProgramCourse>().HasData(
            new ProgramCourse
            {
                Id = ComputerFundamentalsProgramCourseId,
                ProgramId = ComputerOfficeProgramId,
                CourseId = ComputerFundamentalsCourseId,
                CreatedAt = CreatedAt
            },
            new ProgramCourse
            {
                Id = OfficeApplicationsProgramCourseId,
                ProgramId = ComputerOfficeProgramId,
                CourseId = OfficeApplicationsCourseId,
                CreatedAt = CreatedAt
            });
    }
}

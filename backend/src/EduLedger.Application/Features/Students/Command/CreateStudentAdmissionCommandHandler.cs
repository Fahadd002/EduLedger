using Cortex.Mediator.Commands;
using EduLedger.Application.Contracts;
using EduLedger.Application.Exceptions;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using EduLedger.Domain.Utilities;

namespace EduLedger.Application.Features.Students.Command;

public class CreateStudentAdmissionCommandHandler : ICommandHandler<CreateStudentAdmissionCommand, StudentDetailsDTO>
{
    private readonly IApplicationUnitOfWork _unitOfWork;

    public CreateStudentAdmissionCommandHandler(IApplicationUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<StudentDetailsDTO> Handle(CreateStudentAdmissionCommand command, CancellationToken cancellationToken)
    {
        var fullName = (command.FullName ?? string.Empty).Trim();
        var mobile = (command.Mobile ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(fullName)) throw new ArgumentException("Student name is required.");
        if (string.IsNullOrWhiteSpace(mobile)) throw new ArgumentException("Mobile is required.");
        if (command.CourseIds is null || command.CourseIds.Count == 0) throw new ArgumentException("At least one course must be selected.");
        if (command.DiscountPercent < 0 || command.DiscountPercent > 100) throw new ArgumentException("Discount percent must be between 0 and 100.");
        if (decimal.Round(command.DiscountPercent, 2) != command.DiscountPercent) throw new ArgumentException("Discount percent may have at most 2 decimal places.");

        var branch = await _unitOfWork.BranchRepository.GetByIdAsync(command.BranchId, cancellationToken);
        if (branch is null) throw new NotFoundException("Branch not found.");

        var program = await _unitOfWork.TrainingProgramRepository.GetByIdWithCoursesAsync(command.ProgramId, cancellationToken);
        if (program is null) throw new NotFoundException("Program not found.");
        if (!program.IsActive) throw new ArgumentException("Program is not active.");

        var selectedIds = command.CourseIds.Distinct().ToHashSet();
        var programCourses = program.ProgramCourses
            .Where(pc => selectedIds.Contains(pc.CourseId))
            .Select(pc => pc.Course)
            .ToList();

        if (programCourses.Count != selectedIds.Count)
            throw new ArgumentException("One or more selected courses do not belong to the selected program.");
        if (programCourses.Any(c => !c.IsActive))
            throw new ArgumentException("One or more selected courses are inactive.");

        var now = DateTimeOffset.UtcNow;
        var student = new Student
        {
            Id = IdentityGenerator.NewSequentialGuid(),
            FullName = fullName,
            Mobile = mobile,
            CreatedAt = now
        };

        var enrollment = new Enrollment
        {
            Id = IdentityGenerator.NewSequentialGuid(),
            StudentId = student.Id,
            BranchId = command.BranchId,
            ProgramId = command.ProgramId,
            DiscountPercent = Math.Round(command.DiscountPercent, 2),
            EnrolledAt = command.EnrolledAt ?? now,
            CreatedAt = now
        };

        long totalFee = 0;
        long totalPayable = 0;

        foreach (var course in programCourses.OrderBy(c => c.Name))
        {
            totalFee += course.Fee;
        }

        var totalDiscount = (long)Math.Round(
            totalFee * (enrollment.DiscountPercent / 100m),
            MidpointRounding.AwayFromZero);

        var courseList = programCourses.OrderBy(c => c.Name).ToList();
        var discountAmounts = courseList
            .Select(course => (long)Math.Round(
                course.Fee * (enrollment.DiscountPercent / 100m),
                MidpointRounding.AwayFromZero))
            .ToList();

        var discountDifference = totalDiscount - discountAmounts.Sum();
        var adjustmentIndex = 0;
        while (discountDifference != 0)
        {
            if (discountDifference > 0)
            {
                var capacity = courseList[adjustmentIndex].Fee - discountAmounts[adjustmentIndex];
                if (capacity > 0)
                {
                    discountAmounts[adjustmentIndex]++;
                    discountDifference--;
                }
            }
            else
            {
                if (discountAmounts[adjustmentIndex] > 0)
                {
                    discountAmounts[adjustmentIndex]--;
                    discountDifference++;
                }
            }

            adjustmentIndex = (adjustmentIndex + 1) % courseList.Count;
        }

        for (var i = 0; i < courseList.Count; i++)
        {
            var course = courseList[i];
            var discountAmount = discountAmounts[i];
            discountAmount = Math.Clamp(discountAmount, 0, course.Fee);
            var payable = course.Fee - discountAmount;
            totalPayable += payable;

            enrollment.EnrollmentCourses.Add(new EnrollmentCourse
            {
                Id = IdentityGenerator.NewSequentialGuid(),
                EnrollmentId = enrollment.Id,
                CourseId = course.Id,
                CourseNameSnapshot = course.Name,
                UnitFee = course.Fee,
                DiscountAmount = discountAmount,
                PayableAmount = payable,
                CreatedAt = now
            });
        }

        enrollment.TotalFee = totalFee;
        enrollment.TotalDiscount = totalDiscount;
        enrollment.TotalPayable = totalPayable;

        await _unitOfWork.StudentRepository.AddAsync(student, cancellationToken);
        await _unitOfWork.EnrollmentRepository.AddAsync(enrollment, cancellationToken);
        await _unitOfWork.SaveAsync(cancellationToken);

        var details = await _unitOfWork.StudentRepository.GetStudentDetailsAsync(student.Id, cancellationToken);
        if (details is null) throw new NotFoundException("Student created but could not be loaded.");
        return details;
    }
}

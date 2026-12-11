using Autofac.Extras.Moq;
using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Application.Exceptions;
using EduLedger.Application.Features.Students.Command;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using Moq;
using Shouldly;

namespace EduLedger.Application.UnitTests.Features.Students.Commands;

public class CreateStudentAdmissionCommandHandlerTests
{
    private AutoMock _mock = null!;
    private CreateStudentAdmissionCommandHandler _handler = null!;
    private Mock<IApplicationUnitOfWork> _mockUow = null!;
    private Mock<IBranchRepository> _mockBranchRepo = null!;
    private Mock<ITrainingProgramRepository> _mockProgramRepo = null!;
    private Mock<IStudentRepository> _mockStudentRepo = null!;
    private Mock<IEnrollmentRepository> _mockEnrollmentRepo = null!;

    [OneTimeSetUp] public void OneTimeSetUp() => _mock = AutoMock.GetLoose();
    [OneTimeTearDown] public void OneTimeTearDown() => _mock?.Dispose();
    [SetUp]
    public void Setup()
    {
        _mockUow = _mock.Mock<IApplicationUnitOfWork>();
        _mockBranchRepo = _mock.Mock<IBranchRepository>();
        _mockProgramRepo = _mock.Mock<ITrainingProgramRepository>();
        _mockStudentRepo = _mock.Mock<IStudentRepository>();
        _mockEnrollmentRepo = _mock.Mock<IEnrollmentRepository>();
        _handler = _mock.Create<CreateStudentAdmissionCommandHandler>();
    }
    [TearDown]
    public void TearDown() { _mockBranchRepo.Reset(); _mockProgramRepo.Reset(); _mockStudentRepo.Reset(); _mockEnrollmentRepo.Reset(); _mockUow.Reset(); }

    private static (Guid branchId, Guid programId, Course c1, Course c2, TrainingProgram program) Seed()
    {
        var branchId = Guid.NewGuid();
        var programId = Guid.NewGuid();
        var c1 = new Course { Id = Guid.NewGuid(), Name = "C#", Fee = 1000, IsActive = true };
        var c2 = new Course { Id = Guid.NewGuid(), Name = "SQL", Fee = 500, IsActive = true };
        var program = new TrainingProgram
        {
            Id = programId, Name = "Web", IsActive = true,
            ProgramCourses = new List<ProgramCourse>
            {
                new() { CourseId = c1.Id, Course = c1 },
                new() { CourseId = c2.Id, Course = c2 }
            }
        };
        return (branchId, programId, c1, c2, program);
    }

    private void SetupRepos(Guid branchId, Guid programId, TrainingProgram program)
    {
        _mockUow.SetupGet(x => x.BranchRepository).Returns(_mockBranchRepo.Object);
        _mockUow.SetupGet(x => x.TrainingProgramRepository).Returns(_mockProgramRepo.Object);
        _mockUow.SetupGet(x => x.StudentRepository).Returns(_mockStudentRepo.Object);
        _mockUow.SetupGet(x => x.EnrollmentRepository).Returns(_mockEnrollmentRepo.Object);
        _mockBranchRepo.Setup(x => x.GetByIdAsync(branchId, It.IsAny<CancellationToken>())).ReturnsAsync(new Branch { Id = branchId, Name = "Dhaka" });
        _mockProgramRepo.Setup(x => x.GetByIdWithCoursesAsync(programId, It.IsAny<CancellationToken>())).ReturnsAsync(program);
        _mockStudentRepo.Setup(x => x.AddAsync(It.IsAny<Student>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockEnrollmentRepo.Setup(x => x.AddAsync(It.IsAny<Enrollment>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockUow.Setup(x => x.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    }

    [Test]
    public async Task Handle_ValidRequest_CreatesAdmissionAndCalculatesDiscount()
    {
        var (branchId, programId, c1, c2, program) = Seed();
        SetupRepos(branchId, programId, program);

        Enrollment? captured = null;
        _mockEnrollmentRepo.Setup(x => x.AddAsync(It.IsAny<Enrollment>(), It.IsAny<CancellationToken>()))
            .Callback<Enrollment, CancellationToken>((e, _) => captured = e)
            .Returns(Task.CompletedTask);

        var details = new StudentDetailsDTO { StudentId = Guid.NewGuid(), FullName = "Rahim" };
        _mockStudentRepo.Setup(x => x.GetStudentDetailsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(details);

        var command = new CreateStudentAdmissionCommand
        {
            FullName = " Rahim ", Mobile = " 01711111111 ", BranchId = branchId, ProgramId = programId,
            CourseIds = new List<Guid> { c1.Id, c2.Id }, DiscountPercent = 10m
        };

        var result = await _handler.Handle(command, default);

        this.ShouldSatisfyAllConditions(
            () => result.FullName.ShouldBe("Rahim"),
            () => captured.ShouldNotBeNull(),
            () => captured!.TotalFee.ShouldBe(1500),
            () => captured.TotalDiscount.ShouldBe(150), // 10% of 1500
            () => captured.TotalPayable.ShouldBe(1350),
            () => captured.DiscountPercent.ShouldBe(10m),
            () => captured.EnrollmentCourses.Count.ShouldBe(2),
            () => captured.EnrollmentCourses.Sum(x => x.PayableAmount).ShouldBe(1350),
            () => captured.EnrollmentCourses.Sum(x => x.DiscountAmount).ShouldBe(150)
        );
    }

    [Test]
    public async Task Handle_DiscountRounding_AdjustsPerCourseToMatchTotal()
    {
        var branchId = Guid.NewGuid();
        var programId = Guid.NewGuid();
        // 3 courses * 333 = 999, 10% = 99.9 => rounds to 100 total discount
        var courses = Enumerable.Range(1, 3).Select(i => new Course { Id = Guid.NewGuid(), Name = $"C{i}", Fee = 333, IsActive = true }).ToList();
        var program = new TrainingProgram { Id = programId, Name = "P", IsActive = true, ProgramCourses = courses.Select(c => new ProgramCourse { CourseId = c.Id, Course = c }).ToList() };
        SetupRepos(branchId, programId, program);
        Enrollment? captured = null;
        _mockEnrollmentRepo.Setup(x => x.AddAsync(It.IsAny<Enrollment>(), It.IsAny<CancellationToken>()))
            .Callback<Enrollment, CancellationToken>((e, _) => captured = e).Returns(Task.CompletedTask);
        _mockStudentRepo.Setup(x => x.GetStudentDetailsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(new StudentDetailsDTO());

        var command = new CreateStudentAdmissionCommand { FullName = "A", Mobile = "1", BranchId = branchId, ProgramId = programId, CourseIds = courses.Select(c => c.Id).ToList(), DiscountPercent = 10m };
        await _handler.Handle(command, default);

        captured!.TotalDiscount.ShouldBe(100);
        captured.EnrollmentCourses.Sum(x => x.DiscountAmount).ShouldBe(captured.TotalDiscount);
        captured.EnrollmentCourses.Sum(x => x.PayableAmount).ShouldBe(captured.TotalPayable);
        captured.EnrollmentCourses.All(x => x.DiscountAmount >= 0 && x.DiscountAmount <= x.UnitFee).ShouldBeTrue();
    }

    [Test]
    public async Task Handle_BranchNotFound_Throws() { var (b,p,c1,_,prog)=Seed(); _mockUow.SetupGet(x=>x.BranchRepository).Returns(_mockBranchRepo.Object); _mockBranchRepo.Setup(x=>x.GetByIdAsync(b, It.IsAny<CancellationToken>())).ReturnsAsync((Branch?)null); var ex = await Should.ThrowAsync<NotFoundException>(()=>_handler.Handle(new CreateStudentAdmissionCommand{FullName="A",Mobile="1",BranchId=b,ProgramId=p,CourseIds=new List<Guid>{c1.Id},DiscountPercent=0}, default)); ex.Message.ShouldBe("Branch not found."); }

    [Test]
    public async Task Handle_ProgramNotFound_Throws() { var (b,p,c1,_,prog)=Seed(); _mockUow.SetupGet(x=>x.BranchRepository).Returns(_mockBranchRepo.Object); _mockUow.SetupGet(x=>x.TrainingProgramRepository).Returns(_mockProgramRepo.Object); _mockBranchRepo.Setup(x=>x.GetByIdAsync(b, It.IsAny<CancellationToken>())).ReturnsAsync(new Branch{Id=b}); _mockProgramRepo.Setup(x=>x.GetByIdWithCoursesAsync(p, It.IsAny<CancellationToken>())).ReturnsAsync((TrainingProgram?)null); var ex = await Should.ThrowAsync<NotFoundException>(()=>_handler.Handle(new CreateStudentAdmissionCommand{FullName="A",Mobile="1",BranchId=b,ProgramId=p,CourseIds=new List<Guid>{c1.Id},DiscountPercent=0}, default)); ex.Message.ShouldBe("Program not found."); }

    [Test]
    public async Task Handle_InactiveProgram_Throws() { var (b,p,c1,_,prog)=Seed(); prog.IsActive=false; _mockUow.SetupGet(x=>x.BranchRepository).Returns(_mockBranchRepo.Object); _mockUow.SetupGet(x=>x.TrainingProgramRepository).Returns(_mockProgramRepo.Object); _mockBranchRepo.Setup(x=>x.GetByIdAsync(b, It.IsAny<CancellationToken>())).ReturnsAsync(new Branch{Id=b}); _mockProgramRepo.Setup(x=>x.GetByIdWithCoursesAsync(p, It.IsAny<CancellationToken>())).ReturnsAsync(prog); var ex = await Should.ThrowAsync<ArgumentException>(()=>_handler.Handle(new CreateStudentAdmissionCommand{FullName="A",Mobile="1",BranchId=b,ProgramId=p,CourseIds=new List<Guid>{c1.Id},DiscountPercent=0}, default)); ex.Message.ShouldBe("Program is not active."); }

    [Test]
    public async Task Handle_CourseNotInProgram_Throws() { var (b,p,_,_,prog)=Seed(); _mockUow.SetupGet(x=>x.BranchRepository).Returns(_mockBranchRepo.Object); _mockUow.SetupGet(x=>x.TrainingProgramRepository).Returns(_mockProgramRepo.Object); _mockBranchRepo.Setup(x=>x.GetByIdAsync(b, It.IsAny<CancellationToken>())).ReturnsAsync(new Branch{Id=b}); _mockProgramRepo.Setup(x=>x.GetByIdWithCoursesAsync(p, It.IsAny<CancellationToken>())).ReturnsAsync(prog); var ex = await Should.ThrowAsync<ArgumentException>(()=>_handler.Handle(new CreateStudentAdmissionCommand{FullName="A",Mobile="1",BranchId=b,ProgramId=p,CourseIds=new List<Guid>{Guid.NewGuid()},DiscountPercent=0}, default)); ex.Message.ShouldBe("One or more selected courses do not belong to the selected program."); }

    [Test]
    public async Task Handle_InactiveCourse_Throws() { var (b,p,c1,_,prog)=Seed(); c1.IsActive=false; _mockUow.SetupGet(x=>x.BranchRepository).Returns(_mockBranchRepo.Object); _mockUow.SetupGet(x=>x.TrainingProgramRepository).Returns(_mockProgramRepo.Object); _mockBranchRepo.Setup(x=>x.GetByIdAsync(b, It.IsAny<CancellationToken>())).ReturnsAsync(new Branch{Id=b}); _mockProgramRepo.Setup(x=>x.GetByIdWithCoursesAsync(p, It.IsAny<CancellationToken>())).ReturnsAsync(prog); var ex = await Should.ThrowAsync<ArgumentException>(()=>_handler.Handle(new CreateStudentAdmissionCommand{FullName="A",Mobile="1",BranchId=b,ProgramId=p,CourseIds=new List<Guid>{c1.Id},DiscountPercent=0}, default)); ex.Message.ShouldBe("One or more selected courses are inactive."); }

    [TestCase("", "017", "Student name is required.")]
    [TestCase("A", "", "Mobile is required.")]
    public async Task Handle_RequiredFields_Throws(string name, string mobile, string msg)
    {
        var (b,p,c1,_,_) = Seed();
        var ex = await Should.ThrowAsync<ArgumentException>(() => _handler.Handle(new CreateStudentAdmissionCommand { FullName=name, Mobile=mobile, BranchId=b, ProgramId=p, CourseIds=new List<Guid>{c1.Id}, DiscountPercent=0 }, default));
        ex.Message.ShouldBe(msg);
    }

    [Test]
    public async Task Handle_NoCourses_Throws() { var (b,p,_,_,_)=Seed(); var ex = await Should.ThrowAsync<ArgumentException>(()=>_handler.Handle(new CreateStudentAdmissionCommand{FullName="A",Mobile="1",BranchId=b,ProgramId=p,CourseIds=new List<Guid>(),DiscountPercent=0}, default)); ex.Message.ShouldBe("At least one course must be selected."); }

    [TestCase(-1)]
    [TestCase(101)]
    public async Task Handle_InvalidDiscount_Throws(decimal discount)
    { var (b,p,c1,_,_)=Seed(); var ex = await Should.ThrowAsync<ArgumentException>(()=>_handler.Handle(new CreateStudentAdmissionCommand{FullName="A",Mobile="1",BranchId=b,ProgramId=p,CourseIds=new List<Guid>{c1.Id},DiscountPercent=discount}, default)); ex.Message.ShouldBe("Discount percent must be between 0 and 100."); }
}


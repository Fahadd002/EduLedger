using Autofac.Extras.Moq;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Application.Exceptions;
using EduLedger.Application.Features.Programs.Command;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using Moq;
using Shouldly;

namespace EduLedger.Application.UnitTests.Features.Programs.Commands;

public class CreateProgramCommandHandlerTests
{
    private AutoMock _mock = null!;
    private CreateProgramCommandHandler _handler = null!;
    private Mock<IApplicationUnitOfWork> _mockUow = null!;
    private Mock<ITrainingProgramRepository> _mockProgramRepo = null!;
    private Mock<ICourseRepository> _mockCourseRepo = null!;
    private Mock<ICacheService> _mockCache = null!;

    [OneTimeSetUp] public void OneTimeSetUp() => _mock = AutoMock.GetLoose();
    [OneTimeTearDown] public void OneTimeTearDown() => _mock?.Dispose();
    [SetUp]
    public void Setup()
    {
        _mockUow = _mock.Mock<IApplicationUnitOfWork>();
        _mockProgramRepo = _mock.Mock<ITrainingProgramRepository>();
        _mockCourseRepo = _mock.Mock<ICourseRepository>();
        _mockCache = _mock.Mock<ICacheService>();
        _handler = _mock.Create<CreateProgramCommandHandler>();
    }
    [TearDown]
    public void TearDown() { _mockProgramRepo.Reset(); _mockCourseRepo.Reset(); _mockUow.Reset(); _mockCache.Reset(); }

    [Test]
    public async Task Handle_ValidRequest_CreatesProgramAndInvalidatesCache()
    {
        var command = new CreateProgramCommand
        {
            Name = " Web Dev ",
            Description = " desc ",
            IsActive = true,
            Courses = new List<ProgramCourseInputDTO>
            {
                new() { CourseName = "C#", Fee = 5000, Description = "csharp" },
                new() { CourseName = "SQL", Fee = 3000 }
            }
        };
        var createdProgram = new TrainingProgram
        {
            Id = Guid.NewGuid(),
            Name = "Web Dev",
            Description = "desc",
            IsActive = true,
            ProgramCourses = new List<ProgramCourse>
            {
                new() { CourseId = Guid.NewGuid(), Course = new Course { Id = Guid.NewGuid(), Name = "C#", Fee = 5000, IsActive = true } },
                new() { CourseId = Guid.NewGuid(), Course = new Course { Id = Guid.NewGuid(), Name = "SQL", Fee = 3000, IsActive = true } }
            }
        };

        _mockUow.SetupGet(x => x.TrainingProgramRepository).Returns(_mockProgramRepo.Object);
        _mockUow.SetupGet(x => x.CourseRepository).Returns(_mockCourseRepo.Object);
        _mockProgramRepo.Setup(x => x.NameExistsAsync("Web Dev", null, It.IsAny<CancellationToken>())).ReturnsAsync(false).Verifiable();
        _mockCourseRepo.Setup(x => x.GetByNameAsync("C#", It.IsAny<CancellationToken>())).ReturnsAsync((Course?)null).Verifiable();
        _mockCourseRepo.Setup(x => x.GetByNameAsync("SQL", It.IsAny<CancellationToken>())).ReturnsAsync((Course?)null).Verifiable();
        _mockCourseRepo.Setup(x => x.AddAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockProgramRepo.Setup(x => x.AddAsync(It.IsAny<TrainingProgram>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask).Verifiable();
        _mockUow.Setup(x => x.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask).Verifiable();
        _mockCache.Setup(x => x.TryRemoveAsync(CacheKeys.ProgramsAll, It.IsAny<CancellationToken>())).ReturnsAsync(true).Verifiable();
        _mockProgramRepo.Setup(x => x.GetByIdWithCoursesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(createdProgram).Verifiable();

        var result = await _handler.Handle(command, default);

        this.ShouldSatisfyAllConditions(
            () => result.ShouldNotBeNull(),
            () => result.Name.ShouldBe("Web Dev"),
            () => result.TotalFee.ShouldBe(8000),
            () => result.Courses.Count.ShouldBe(2),
            () => _mockCourseRepo.Verify(x => x.AddAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Exactly(2)),
            () => _mockCache.VerifyAll(),
            () => _mockProgramRepo.VerifyAll()
        );
    }

    [Test]
    public async Task Handle_DuplicateProgramName_ThrowsDuplicateDataException()
    {
        var command = new CreateProgramCommand { Name = "Web Dev", Courses = new List<ProgramCourseInputDTO> { new() { CourseName = "C#", Fee = 1 } } };
        _mockUow.SetupGet(x => x.TrainingProgramRepository).Returns(_mockProgramRepo.Object);
        _mockProgramRepo.Setup(x => x.NameExistsAsync("Web Dev", null, It.IsAny<CancellationToken>())).ReturnsAsync(true).Verifiable();

        var ex = await Should.ThrowAsync<DuplicateDataException>(() => _handler.Handle(command, default));
        ex.Message.ShouldBe("Program name already exists.");
        _mockUow.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_EmptyName_ThrowsArgumentException()
    {
        var command = new CreateProgramCommand { Name = " ", Courses = new List<ProgramCourseInputDTO> { new() { CourseName = "C#", Fee = 1 } } };
        var ex = await Should.ThrowAsync<ArgumentException>(() => _handler.Handle(command, default));
        ex.Message.ShouldBe("Program name is required.");
    }

    [Test]
    public async Task Handle_NoCourses_ThrowsArgumentException()
    {
        var command = new CreateProgramCommand { Name = "Web Dev", Courses = new List<ProgramCourseInputDTO>() };
        var ex = await Should.ThrowAsync<ArgumentException>(() => _handler.Handle(command, default));
        ex.Message.ShouldBe("At least one course is required.");
    }

    [Test]
    public async Task Handle_DuplicateCourseInRequest_ThrowsArgumentException()
    {
        var command = new CreateProgramCommand
        {
            Name = "Web Dev",
            Courses = new List<ProgramCourseInputDTO>
            {
                new() { CourseName = "C#", Fee = 1 },
                new() { CourseName = "c#", Fee = 2 }
            }
        };
        _mockUow.SetupGet(x => x.TrainingProgramRepository).Returns(_mockProgramRepo.Object);
        _mockUow.SetupGet(x => x.CourseRepository).Returns(_mockCourseRepo.Object);
        _mockProgramRepo.Setup(x => x.NameExistsAsync("Web Dev", null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mockCourseRepo.Setup(x => x.GetByNameAsync("C#", It.IsAny<CancellationToken>())).ReturnsAsync((Course?)null);
        _mockCourseRepo.Setup(x => x.AddAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var ex = await Should.ThrowAsync<ArgumentException>(() => _handler.Handle(command, default));
        ex.Message.ShouldContain("Duplicate course");
    }

    [Test]
    public async Task Handle_NegativeFee_ThrowsArgumentException()
    {
        var command = new CreateProgramCommand { Name = "Web Dev", Courses = new List<ProgramCourseInputDTO> { new() { CourseName = "C#", Fee = -1 } } };
        _mockUow.SetupGet(x => x.TrainingProgramRepository).Returns(_mockProgramRepo.Object);
        _mockProgramRepo.Setup(x => x.NameExistsAsync("Web Dev", null, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var ex = await Should.ThrowAsync<ArgumentException>(() => _handler.Handle(command, default));
        ex.Message.ShouldBe("Course fee cannot be negative.");
    }

    [Test]
    public async Task Handle_ExistingCourse_ReusesCourse()
    {
        var existingCourse = new Course { Id = Guid.NewGuid(), Name = "C#", Fee = 5000, IsActive = true };
        var command = new CreateProgramCommand { Name = "Web Dev", Courses = new List<ProgramCourseInputDTO> { new() { CourseName = "C#", Fee = 9999 } } };
        var createdProgram = new TrainingProgram
        {
            Id = Guid.NewGuid(), Name = "Web Dev", IsActive = true,
            ProgramCourses = new List<ProgramCourse> { new() { CourseId = existingCourse.Id, Course = existingCourse } }
        };

        _mockUow.SetupGet(x => x.TrainingProgramRepository).Returns(_mockProgramRepo.Object);
        _mockUow.SetupGet(x => x.CourseRepository).Returns(_mockCourseRepo.Object);
        _mockProgramRepo.Setup(x => x.NameExistsAsync("Web Dev", null, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        _mockCourseRepo.Setup(x => x.GetByNameAsync("C#", It.IsAny<CancellationToken>())).ReturnsAsync(existingCourse).Verifiable();
        _mockProgramRepo.Setup(x => x.AddAsync(It.IsAny<TrainingProgram>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockUow.Setup(x => x.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockCache.Setup(x => x.TryRemoveAsync(CacheKeys.ProgramsAll, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _mockProgramRepo.Setup(x => x.GetByIdWithCoursesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(createdProgram);

        var result = await _handler.Handle(command, default);

        result.TotalFee.ShouldBe(5000); // uses existing course fee
        _mockCourseRepo.Verify(x => x.AddAsync(It.IsAny<Course>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockCourseRepo.VerifyAll();
    }
}


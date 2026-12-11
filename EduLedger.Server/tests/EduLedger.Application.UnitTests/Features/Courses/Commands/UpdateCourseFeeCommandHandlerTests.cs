using Autofac.Extras.Moq;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Application.Exceptions;
using EduLedger.Application.Features.Courses.Command;
using EduLedger.Domain.Entities;
using Moq;
using Shouldly;

namespace EduLedger.Application.UnitTests.Features.Courses.Commands;

public class UpdateCourseFeeCommandHandlerTests
{
    private AutoMock _mock = null!;
    private UpdateCourseFeeCommandHandler _handler = null!;
    private Mock<IApplicationUnitOfWork> _mockUow = null!;
    private Mock<ICourseRepository> _mockRepo = null!;
    private Mock<ICacheService> _mockCache = null!;

    [OneTimeSetUp] public void OneTimeSetUp() => _mock = AutoMock.GetLoose();
    [OneTimeTearDown] public void OneTimeTearDown() => _mock?.Dispose();
    [SetUp]
    public void Setup()
    {
        _mockUow = _mock.Mock<IApplicationUnitOfWork>();
        _mockRepo = _mock.Mock<ICourseRepository>();
        _mockCache = _mock.Mock<ICacheService>();
        _handler = _mock.Create<UpdateCourseFeeCommandHandler>();
    }
    [TearDown] public void TearDown() { _mockRepo.Reset(); _mockUow.Reset(); _mockCache.Reset(); }

    [Test]
    public async Task Handle_Valid_UpdatesFeeAndInvalidatesCache()
    {
        var course = new Course { Id = Guid.NewGuid(), Name = "C#", Fee = 1000, IsActive = true };
        _mockUow.SetupGet(x => x.CourseRepository).Returns(_mockRepo.Object);
        _mockRepo.Setup(x => x.GetByIdAsync(course.Id, It.IsAny<CancellationToken>())).ReturnsAsync(course).Verifiable();
        _mockRepo.Setup(x => x.Edit(course));
        _mockUow.Setup(x => x.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask).Verifiable();
        _mockCache.Setup(x => x.TryRemoveAsync(CacheKeys.ProgramsAll, It.IsAny<CancellationToken>())).ReturnsAsync(true).Verifiable();

        var result = await _handler.Handle(new UpdateCourseFeeCommand { CourseId = course.Id, Fee = 2500 }, default);

        this.ShouldSatisfyAllConditions(
            () => result.Fee.ShouldBe(2500),
            () => course.Fee.ShouldBe(2500),
            () => course.UpdatedAt.ShouldNotBeNull(),
            () => _mockRepo.Verify(x => x.Edit(course), Times.Once),
            () => _mockCache.VerifyAll()
        );
    }

    [Test]
    public async Task Handle_NegativeFee_Throws()
    {
        var ex = await Should.ThrowAsync<ArgumentException>(() => _handler.Handle(new UpdateCourseFeeCommand { CourseId = Guid.NewGuid(), Fee = -1 }, default));
        ex.Message.ShouldBe("Fee cannot be negative.");
        _mockRepo.Verify(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_NotFound_Throws()
    {
        var id = Guid.NewGuid();
        _mockUow.SetupGet(x => x.CourseRepository).Returns(_mockRepo.Object);
        _mockRepo.Setup(x => x.GetByIdAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((Course?)null);

        var ex = await Should.ThrowAsync<NotFoundException>(() => _handler.Handle(new UpdateCourseFeeCommand { CourseId = id, Fee = 100 }, default));
        ex.Message.ShouldBe("Course not found.");
        _mockUow.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}


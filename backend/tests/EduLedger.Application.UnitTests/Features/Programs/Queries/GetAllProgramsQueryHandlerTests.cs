using Autofac.Extras.Moq;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Application.Features.Programs.Query;
using EduLedger.Domain.DTOs;
using Moq;
using Shouldly;

namespace EduLedger.Application.UnitTests.Features.Programs.Queries;

public class GetAllProgramsQueryHandlerTests
{
    private AutoMock _mock = null!;
    private GetAllProgramsQueryHandler _handler = null!;
    private Mock<IApplicationUnitOfWork> _mockUow = null!;
    private Mock<ITrainingProgramRepository> _mockRepo = null!;
    private Mock<ICacheService> _mockCache = null!;

    [OneTimeSetUp] public void OneTimeSetUp() => _mock = AutoMock.GetLoose();
    [OneTimeTearDown] public void OneTimeTearDown() => _mock?.Dispose();
    [SetUp]
    public void Setup()
    {
        _mockUow = _mock.Mock<IApplicationUnitOfWork>();
        _mockRepo = _mock.Mock<ITrainingProgramRepository>();
        _mockCache = _mock.Mock<ICacheService>();
        _handler = _mock.Create<GetAllProgramsQueryHandler>();
    }
    [TearDown] public void TearDown() { _mockRepo.Reset(); _mockUow.Reset(); _mockCache.Reset(); }

    [Test]
    public async Task Handle_CacheHit_ReturnsCached()
    {
        var cached = new List<ProgramDTO> { new() { Id = Guid.NewGuid(), Name = "Cached" } };
        _mockCache.Setup(x => x.TryGetAsync<List<ProgramDTO>>(CacheKeys.ProgramsAll, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, cached)).Verifiable();

        var result = await _handler.Handle(new GetAllProgramsQuery(), default);

        result.ShouldBeSameAs(cached);
        _mockRepo.Verify(x => x.GetAllWithCoursesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_CacheMiss_LoadsAndCaches()
    {
        var items = new List<ProgramDTO> { new() { Id = Guid.NewGuid(), Name = "DB" } };
        _mockCache.Setup(x => x.TryGetAsync<List<ProgramDTO>>(CacheKeys.ProgramsAll, It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, (List<ProgramDTO>?)null));
        _mockUow.SetupGet(x => x.TrainingProgramRepository).Returns(_mockRepo.Object);
        _mockRepo.Setup(x => x.GetAllWithCoursesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(items).Verifiable();
        _mockCache.Setup(x => x.TrySetAsync(CacheKeys.ProgramsAll, It.IsAny<List<ProgramDTO>>(), TimeSpan.FromMinutes(5), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true).Verifiable();

        var result = await _handler.Handle(new GetAllProgramsQuery(), default);

        result.Count.ShouldBe(1);
        result[0].Name.ShouldBe("DB");
        _mockRepo.VerifyAll();
        _mockCache.VerifyAll();
    }
}

using Autofac.Extras.Moq;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Application.Features.Branches.Query;
using EduLedger.Domain.DTOs;
using Moq;
using Shouldly;

namespace EduLedger.Application.UnitTests.Features.Branches.Queries;

public class GetAllBranchesQueryHandlerTests
{
    private AutoMock _mock = null!;
    private GetAllBranchesQueryHandler _handler = null!;
    private Mock<IApplicationUnitOfWork> _mockUow = null!;
    private Mock<IBranchRepository> _mockRepo = null!;
    private Mock<ICacheService> _mockCache = null!;

    [OneTimeSetUp] public void OneTimeSetUp() => _mock = AutoMock.GetLoose();
    [OneTimeTearDown] public void OneTimeTearDown() => _mock?.Dispose();
    [SetUp]
    public void Setup()
    {
        _mockUow = _mock.Mock<IApplicationUnitOfWork>();
        _mockRepo = _mock.Mock<IBranchRepository>();
        _mockCache = _mock.Mock<ICacheService>();
        _handler = _mock.Create<GetAllBranchesQueryHandler>();
    }
    [TearDown]
    public void TearDown() { _mockRepo.Reset(); _mockUow.Reset(); _mockCache.Reset(); }

    [Test]
    public async Task Handle_CacheHit_ReturnsCached()
    {
        var cached = new List<PagedBranchListDTO> { new() { Id = Guid.NewGuid(), Name = "Cached" } };
        _mockCache.Setup(x => x.TryGetAsync<List<PagedBranchListDTO>>(CacheKeys.BranchesAll, It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, cached)).Verifiable();

        var result = await _handler.Handle(new GetAllBranchesQuery(), default);

        result.ShouldBeSameAs(cached);
        _mockRepo.Verify(x => x.GetAllBranches(It.IsAny<CancellationToken>()), Times.Never);
        _mockCache.VerifyAll();
    }

    [Test]
    public async Task Handle_CacheMiss_LoadsAndCaches()
    {
        var items = new List<PagedBranchListDTO> { new() { Id = Guid.NewGuid(), Name = "DB" } };
        _mockCache.Setup(x => x.TryGetAsync<List<PagedBranchListDTO>>(CacheKeys.BranchesAll, It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, (List<PagedBranchListDTO>?)null)).Verifiable();
        _mockUow.SetupGet(x => x.BranchRepository).Returns(_mockRepo.Object).Verifiable();
        _mockRepo.Setup(x => x.GetAllBranches(It.IsAny<CancellationToken>())).ReturnsAsync(items).Verifiable();
        _mockCache.Setup(x => x.TrySetAsync(CacheKeys.BranchesAll, It.IsAny<List<PagedBranchListDTO>>(), TimeSpan.FromMinutes(10), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true).Verifiable();

        var result = await _handler.Handle(new GetAllBranchesQuery(), default);

        this.ShouldSatisfyAllConditions(
            () => result.Count.ShouldBe(1),
            () => result[0].Name.ShouldBe("DB"),
            () => _mockRepo.VerifyAll(),
            () => _mockCache.VerifyAll()
        );
    }
}

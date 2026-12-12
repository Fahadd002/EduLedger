using Autofac.Extras.Moq;
using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Application.Features.Reports.Query;
using EduLedger.Domain.DTOs;
using Moq;
using Shouldly;

namespace EduLedger.Application.UnitTests.Features.Reports.Queries;

public class GetDailyCollectionQueryHandlerTests
{
    private AutoMock _mock = null!;
    private GetDailyCollectionQueryHandler _handler = null!;
    private Mock<IApplicationUnitOfWork> _mockUow = null!;
    private Mock<IReportRepository> _mockRepo = null!;

    [OneTimeSetUp] public void OneTimeSetUp() => _mock = AutoMock.GetLoose();
    [OneTimeTearDown] public void OneTimeTearDown() => _mock?.Dispose();
    [SetUp] public void Setup() { _mockUow = _mock.Mock<IApplicationUnitOfWork>(); _mockRepo = _mock.Mock<IReportRepository>(); _handler = _mock.Create<GetDailyCollectionQueryHandler>(); }
    [TearDown] public void TearDown() { _mockRepo.Reset(); _mockUow.Reset(); }

    [Test]
    public async Task Handle_ReturnsReport()
    {
        var branchId = Guid.NewGuid();
        var date = new DateOnly(2026, 12, 11);
        var report = new DailyCollectionReportDTO { BranchId = branchId, Date = date, TotalCollection = 5000, NetCollection = 4000, TotalReversal = 1000 };
        _mockUow.SetupGet(x => x.ReportRepository).Returns(_mockRepo.Object).Verifiable();
        _mockRepo.Setup(x => x.GetDailyCollectionAsync(branchId, date, It.IsAny<CancellationToken>())).ReturnsAsync(report).Verifiable();

        var result = await _handler.Handle(new GetDailyCollectionQuery { BranchId = branchId, Date = date }, default);

        result.ShouldNotBeNull();
        result!.NetCollection.ShouldBe(4000);
        _mockRepo.VerifyAll();
    }

    [Test]
    public async Task Handle_BranchNotFound_ReturnsNull()
    {
        var branchId = Guid.NewGuid();
        var date = new DateOnly(2026, 12, 11);
        _mockUow.SetupGet(x => x.ReportRepository).Returns(_mockRepo.Object);
        _mockRepo.Setup(x => x.GetDailyCollectionAsync(branchId, date, It.IsAny<CancellationToken>())).ReturnsAsync((DailyCollectionReportDTO?)null);

        var result = await _handler.Handle(new GetDailyCollectionQuery { BranchId = branchId, Date = date }, default);

        result.ShouldBeNull();
    }
}

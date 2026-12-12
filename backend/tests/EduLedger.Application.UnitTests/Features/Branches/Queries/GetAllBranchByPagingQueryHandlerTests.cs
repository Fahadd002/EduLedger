using Autofac.Extras.Moq;
using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Application.Features.Branches.Query;
using EduLedger.Domain.DTOs;
using Moq;
using Shouldly;

namespace EduLedger.Application.UnitTests.Features.Branches.Queries;

public class GetAllBranchByPagingQueryHandlerTests
{
    private AutoMock _mock = null!;
    private GetAllBranchByPagingQueryHandler _handler = null!;
    private Mock<IApplicationUnitOfWork> _mockUow = null!;
    private Mock<IBranchRepository> _mockRepo = null!;

    [OneTimeSetUp] public void OneTimeSetUp() => _mock = AutoMock.GetLoose();
    [OneTimeTearDown] public void OneTimeTearDown() => _mock?.Dispose();
    [SetUp]
    public void Setup()
    {
        _mockUow = _mock.Mock<IApplicationUnitOfWork>();
        _mockRepo = _mock.Mock<IBranchRepository>();
        _handler = _mock.Create<GetAllBranchByPagingQueryHandler>();
    }
    [TearDown]
    public void TearDown() { _mockRepo.Reset(); _mockUow.Reset(); }

    [Test]
    public async Task Handle_ReturnsPagedResult()
    {
        var query = new GetAllBranchByPagingQuery { PageIndex = 0, PageSize = 10, SearchText = "dh", SortText = "Name ASC" };
        var expected = (new List<PagedBranchListDTO> { new() { Name = "Dhaka" } } as IList<PagedBranchListDTO>, 1, 1);
        _mockUow.SetupGet(x => x.BranchRepository).Returns(_mockRepo.Object).Verifiable();
        _mockRepo.Setup(x => x.GetPagedBranches(query, It.IsAny<CancellationToken>())).ReturnsAsync(expected).Verifiable();

        var result = await _handler.Handle(query, default);

        this.ShouldSatisfyAllConditions(
            () => result.Item1.Count.ShouldBe(1),
            () => result.Item2.ShouldBe(1),
            () => result.Item3.ShouldBe(1),
            () => _mockRepo.VerifyAll()
        );
    }
}

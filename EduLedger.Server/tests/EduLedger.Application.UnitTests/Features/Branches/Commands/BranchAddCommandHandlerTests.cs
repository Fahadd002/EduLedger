using Autofac.Extras.Moq;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Application.Exceptions;
using EduLedger.Application.Features.Branches.Command;
using EduLedger.Domain.Entities;
using MapsterMapper;
using Moq;
using Shouldly;

namespace EduLedger.Application.UnitTests.Features.Branches.Commands;

public class BranchAddCommandHandlerTests
{
    private AutoMock _mock = null!;
    private BranchAddCommandHandler _handler = null!;
    private Mock<IApplicationUnitOfWork> _mockUnitOfWork = null!;
    private Mock<IBranchRepository> _mockBranchRepository = null!;
    private Mock<IMapper> _mockMapper = null!;
    private Mock<ICacheService> _mockCache = null!;

    [OneTimeSetUp]
    public void OneTimeSetUp() => _mock = AutoMock.GetLoose();

    [OneTimeTearDown]
    public void OneTimeTearDown() => _mock?.Dispose();

    [SetUp]
    public void Setup()
    {
        _mockUnitOfWork = _mock.Mock<IApplicationUnitOfWork>();
        _mockBranchRepository = _mock.Mock<IBranchRepository>();
        _mockMapper = _mock.Mock<IMapper>();
        _mockCache = _mock.Mock<ICacheService>();
        _handler = _mock.Create<BranchAddCommandHandler>();
    }

    [TearDown]
    public void TearDown()
    {
        _mockMapper.Reset();
        _mockBranchRepository.Reset();
        _mockUnitOfWork.Reset();
        _mockCache.Reset();
    }

    [Test]
    public async Task Handle_UniqueBranchName_AddsBranchAndInvalidatesCache()
    {
        var command = new BranchAddCommand { Name = "Dhaka Main", Address = "Mirpur", IsActive = true };
        var branch = new Branch { Name = command.Name, Address = command.Address, IsActive = true };

        _mockUnitOfWork.SetupGet(x => x.BranchRepository).Returns(_mockBranchRepository.Object).Verifiable();
        _mockBranchRepository.Setup(x => x.IsDuplicateBranchName(command.Name, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false).Verifiable();
        _mockMapper.Setup(x => x.Map<Branch>(command)).Returns(branch).Verifiable();
        _mockBranchRepository.Setup(x => x.GetLastBranchIdentity(It.IsAny<CancellationToken>()))
            .ReturnsAsync(((short)2, "B-002")).Verifiable();
        _mockBranchRepository.Setup(x => x.AddAsync(branch, It.IsAny<CancellationToken>())).Returns(Task.CompletedTask).Verifiable();
        _mockUnitOfWork.Setup(x => x.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask).Verifiable();
        _mockCache.Setup(x => x.TryRemoveAsync(CacheKeys.BranchesAll, It.IsAny<CancellationToken>())).ReturnsAsync(true).Verifiable();

        var result = await _handler.Handle(command, default);

        this.ShouldSatisfyAllConditions(
            () => result.ShouldNotBeNull(),
            () => result.Id.ShouldNotBe(Guid.Empty),
            () => result.Name.ShouldBe("Dhaka Main"),
            () => result.BranchNumber.ShouldBe((short)3),
            () => result.Code.ShouldBe("B-003"),
            () => _mockBranchRepository.VerifyAll(),
            () => _mockUnitOfWork.VerifyAll(),
            () => _mockMapper.VerifyAll(),
            () => _mockCache.VerifyAll()
        );
    }

    [Test]
    public async Task Handle_DuplicateBranchName_ThrowsDuplicateDataException()
    {
        var command = new BranchAddCommand { Name = "Dhaka Main", Address = "Mirpur", IsActive = true };

        _mockUnitOfWork.SetupGet(x => x.BranchRepository).Returns(_mockBranchRepository.Object).Verifiable();
        _mockBranchRepository.Setup(x => x.IsDuplicateBranchName(command.Name, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true).Verifiable();

        var ex = await Should.ThrowAsync<DuplicateDataException>(() => _handler.Handle(command, default));

        this.ShouldSatisfyAllConditions(
            () => ex.Message.ShouldBe("Branch name is duplicate"),
            () => _mockBranchRepository.Verify(x => x.AddAsync(It.IsAny<Branch>(), It.IsAny<CancellationToken>()), Times.Never),
            () => _mockUnitOfWork.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Never),
            () => _mockCache.Verify(x => x.TryRemoveAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never)
        );
    }
}


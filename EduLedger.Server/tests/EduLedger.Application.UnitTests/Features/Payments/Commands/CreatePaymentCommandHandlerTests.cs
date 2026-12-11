using Autofac.Extras.Moq;
using EduLedger.Application.Common.Caching;
using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Application.Exceptions;
using EduLedger.Application.Features.Payments.Command;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;
using Microsoft.Extensions.Logging;
using Moq;
using Shouldly;
using System.Text.Json;

namespace EduLedger.Application.UnitTests.Features.Payments.Commands;

public class CreatePaymentCommandHandlerTests
{
    private AutoMock _mock = null!;
    private CreatePaymentCommandHandler _handler = null!;
    private Mock<IApplicationUnitOfWork> _mockUow = null!;
    private Mock<IBranchRepository> _mockBranchRepo = null!;
    private Mock<IEnrollmentRepository> _mockEnrollmentRepo = null!;
    private Mock<IPaymentRepository> _mockPaymentRepo = null!;
    private Mock<IBranchReceiptCounterRepository> _mockCounterRepo = null!;
    private Mock<IIdempotencyRepository> _mockIdempotencyRepo = null!;
    private Mock<ICacheService> _mockCache = null!;

    [OneTimeSetUp] public void OneTimeSetUp() => _mock = AutoMock.GetLoose();
    [OneTimeTearDown] public void OneTimeTearDown() => _mock?.Dispose();
    [SetUp]
    public void Setup()
    {
        _mockUow = _mock.Mock<IApplicationUnitOfWork>();
        _mockBranchRepo = _mock.Mock<IBranchRepository>();
        _mockEnrollmentRepo = _mock.Mock<IEnrollmentRepository>();
        _mockPaymentRepo = _mock.Mock<IPaymentRepository>();
        _mockCounterRepo = _mock.Mock<IBranchReceiptCounterRepository>();
        _mockIdempotencyRepo = _mock.Mock<IIdempotencyRepository>();
        _mockCache = _mock.Mock<ICacheService>();
        _mock.Mock<ILogger<CreatePaymentCommandHandler>>();
        _handler = _mock.Create<CreatePaymentCommandHandler>();
    }
    [TearDown]
    public void TearDown()
    {
        _mockBranchRepo.Reset(); _mockEnrollmentRepo.Reset(); _mockPaymentRepo.Reset();
        _mockCounterRepo.Reset(); _mockIdempotencyRepo.Reset(); _mockUow.Reset(); _mockCache.Reset();
    }

    private void WireRepos()
    {
        _mockUow.SetupGet(x => x.BranchRepository).Returns(_mockBranchRepo.Object);
        _mockUow.SetupGet(x => x.EnrollmentRepository).Returns(_mockEnrollmentRepo.Object);
        _mockUow.SetupGet(x => x.PaymentRepository).Returns(_mockPaymentRepo.Object);
        _mockUow.SetupGet(x => x.BranchReceiptCounterRepository).Returns(_mockCounterRepo.Object);
        _mockUow.SetupGet(x => x.IdempotencyRepository).Returns(_mockIdempotencyRepo.Object);
    }

    private static CreatePaymentCommand ValidCommand(Guid? studentId = null, Guid? branchId = null) => new()
    {
        StudentId = studentId ?? Guid.NewGuid(),
        ReceivingBranchId = branchId ?? Guid.NewGuid(),
        Amount = 1000,
        IdempotencyKey = Guid.NewGuid().ToString()
    };

    private void SetupHappyPath(CreatePaymentCommand cmd, Enrollment enrollment, Branch branch, string key)
    {
        WireRepos();
        _mockBranchRepo.Setup(x => x.GetByIdAsync(cmd.ReceivingBranchId, It.IsAny<CancellationToken>())).ReturnsAsync(branch);
        _mockCache.Setup(x => x.TryGetAsync<PaymentResultDTO>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((false, (PaymentResultDTO?)null));
        _mockCache.Setup(x => x.TryAcquireLockAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IAsyncDisposable?)new DummyLease());
        _mockCache.Setup(x => x.TrySetAsync(It.IsAny<string>(), It.IsAny<PaymentResultDTO>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _mockUow.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockUow.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockUow.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockUow.Setup(x => x.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockIdempotencyRepo.Setup(x => x.TryCreateAsync(key, "create-payment", It.IsAny<CancellationToken>()))
            .ReturnsAsync((new IdempotencyRecord { Key = key, Operation = "create-payment" }, true));
        _mockEnrollmentRepo.Setup(x => x.GetLatestByStudentIdWithPaymentsAsync(cmd.StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(enrollment);
        _mockCounterRepo.Setup(x => x.GetNextReceiptNumberAsync(cmd.ReceivingBranchId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _mockPaymentRepo.Setup(x => x.AddAsync(It.IsAny<Payment>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    }

    [Test]
    public async Task Handle_ValidPayment_CreatesPaymentAndReturnsResult()
    {
        var cmd = ValidCommand();
        var key = cmd.IdempotencyKey!;
        var branch = new Branch { Id = cmd.ReceivingBranchId, BranchNumber = 1, Name = "Dhaka" };
        var enrollment = new Enrollment { Id = Guid.NewGuid(), StudentId = cmd.StudentId, TotalPayable = 5000, Payments = new List<Payment>() };
        SetupHappyPath(cmd, enrollment, branch, key);

        var result = await _handler.Handle(cmd, default);

        this.ShouldSatisfyAllConditions(
            () => result.Amount.ShouldBe(1000),
            () => result.TotalPayable.ShouldBe(5000),
            () => result.TotalPaid.ShouldBe(1000),
            () => result.CurrentDue.ShouldBe(4000),
            () => result.ReceiptNumber.ShouldBe("0010000001"),
            () => result.ReceivingBranchId.ShouldBe(cmd.ReceivingBranchId),
            () => _mockPaymentRepo.Verify(x => x.AddAsync(It.IsAny<Payment>(), It.IsAny<CancellationToken>()), Times.Once),
            () => _mockUow.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once)
        );
    }

    [Test]
    public async Task Handle_AmountExceedsDue_ThrowsUnprocessable()
    {
        var cmd = ValidCommand();
        cmd.Amount = 6000;
        var key = cmd.IdempotencyKey!;
        var branch = new Branch { Id = cmd.ReceivingBranchId, BranchNumber = 1 };
        var enrollment = new Enrollment { Id = Guid.NewGuid(), StudentId = cmd.StudentId, TotalPayable = 5000, Payments = new List<Payment>() };
        SetupHappyPath(cmd, enrollment, branch, key);

        var ex = await Should.ThrowAsync<UnprocessableEntityException>(() => _handler.Handle(cmd, default));
        ex.Message.ShouldContain("exceeds current due");
        _mockUow.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Handle_NonPositiveAmount_Throws()
    {
        var cmd = ValidCommand();
        cmd.Amount = 0;
        var ex = await Should.ThrowAsync<ArgumentException>(() => _handler.Handle(cmd, default));
        ex.Message.ShouldBe("Payment amount must be greater than zero.");
    }

    [Test]
    public async Task Handle_BranchNotFound_Throws()
    {
        WireRepos();
        var cmd = ValidCommand();
        _mockBranchRepo.Setup(x => x.GetByIdAsync(cmd.ReceivingBranchId, It.IsAny<CancellationToken>())).ReturnsAsync((Branch?)null);
        var ex = await Should.ThrowAsync<NotFoundException>(() => _handler.Handle(cmd, default));
        ex.Message.ShouldBe("Receiving branch not found.");
    }

    [Test]
    public async Task Handle_MissingIdempotencyKey_Throws()
    {
        WireRepos();
        var cmd = ValidCommand();
        cmd.IdempotencyKey = "";
        _mockBranchRepo.Setup(x => x.GetByIdAsync(cmd.ReceivingBranchId, It.IsAny<CancellationToken>())).ReturnsAsync(new Branch { Id = cmd.ReceivingBranchId, BranchNumber = 1 });
        var ex = await Should.ThrowAsync<ArgumentException>(() => _handler.Handle(cmd, default));
        ex.Message.ShouldContain("Idempotency-Key");
    }

    [Test]
    public async Task Handle_CachedResponse_ReturnsCachedWithoutTransaction()
    {
        WireRepos();
        var cmd = ValidCommand();
        var cached = new PaymentResultDTO { PaymentId = Guid.NewGuid(), ReceiptNumber = "0010000001", Amount = 1000 };
        _mockBranchRepo.Setup(x => x.GetByIdAsync(cmd.ReceivingBranchId, It.IsAny<CancellationToken>())).ReturnsAsync(new Branch { Id = cmd.ReceivingBranchId, BranchNumber = 1 });
        _mockCache.Setup(x => x.TryGetAsync<PaymentResultDTO>(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((true, cached));

        var result = await _handler.Handle(cmd, default);

        result.ShouldBeSameAs(cached);
        _mockUow.Verify(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_DuplicateIdempotencyKey_ReturnsStoredResponse()
    {
        WireRepos();
        var cmd = ValidCommand();
        var key = cmd.IdempotencyKey!;
        var branch = new Branch { Id = cmd.ReceivingBranchId, BranchNumber = 1 };
        var stored = new PaymentResultDTO { PaymentId = Guid.NewGuid(), ReceiptNumber = "0010000001", Amount = 1000 };
        var record = new IdempotencyRecord { Key = key, Operation = "create-payment", ResponseJson = JsonSerializer.Serialize(stored) };

        _mockBranchRepo.Setup(x => x.GetByIdAsync(cmd.ReceivingBranchId, It.IsAny<CancellationToken>())).ReturnsAsync(branch);
        _mockCache.Setup(x => x.TryGetAsync<PaymentResultDTO>(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((false, (PaymentResultDTO?)null));
        _mockCache.Setup(x => x.TryAcquireLockAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>())).ReturnsAsync((IAsyncDisposable?)new DummyLease());
        _mockCache.Setup(x => x.TrySetAsync(It.IsAny<string>(), It.IsAny<PaymentResultDTO>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _mockUow.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockUow.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockIdempotencyRepo.Setup(x => x.TryCreateAsync(key, "create-payment", It.IsAny<CancellationToken>())).ReturnsAsync((record, false));

        var result = await _handler.Handle(cmd, default);

        result.ReceiptNumber.ShouldBe("0010000001");
        _mockPaymentRepo.Verify(x => x.AddAsync(It.IsAny<Payment>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockUow.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_IdempotencyKeyUsedForDifferentOperation_ThrowsConflict()
    {
        WireRepos();
        var cmd = ValidCommand();
        var key = cmd.IdempotencyKey!;
        var branch = new Branch { Id = cmd.ReceivingBranchId, BranchNumber = 1 };
        var record = new IdempotencyRecord { Key = key, Operation = "reverse-payment" };

        _mockBranchRepo.Setup(x => x.GetByIdAsync(cmd.ReceivingBranchId, It.IsAny<CancellationToken>())).ReturnsAsync(branch);
        _mockCache.Setup(x => x.TryGetAsync<PaymentResultDTO>(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((false, (PaymentResultDTO?)null));
        _mockCache.Setup(x => x.TryAcquireLockAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>())).ReturnsAsync((IAsyncDisposable?)new DummyLease());
        _mockUow.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockUow.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockIdempotencyRepo.Setup(x => x.TryCreateAsync(key, "create-payment", It.IsAny<CancellationToken>())).ReturnsAsync((record, false));

        var ex = await Should.ThrowAsync<ConflictException>(() => _handler.Handle(cmd, default));
        ex.Message.ShouldContain("different operation");
    }

    [Test]
    public async Task Handle_EnrollmentNotFound_Throws()
    {
        var cmd = ValidCommand();
        var key = cmd.IdempotencyKey!;
        var branch = new Branch { Id = cmd.ReceivingBranchId, BranchNumber = 1 };
        WireRepos();
        _mockBranchRepo.Setup(x => x.GetByIdAsync(cmd.ReceivingBranchId, It.IsAny<CancellationToken>())).ReturnsAsync(branch);
        _mockCache.Setup(x => x.TryGetAsync<PaymentResultDTO>(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((false, (PaymentResultDTO?)null));
        _mockCache.Setup(x => x.TryAcquireLockAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>())).ReturnsAsync((IAsyncDisposable?)new DummyLease());
        _mockUow.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockUow.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockIdempotencyRepo.Setup(x => x.TryCreateAsync(key, "create-payment", It.IsAny<CancellationToken>())).ReturnsAsync((new IdempotencyRecord { Key = key, Operation = "create-payment" }, true));
        _mockEnrollmentRepo.Setup(x => x.GetLatestByStudentIdWithPaymentsAsync(cmd.StudentId, It.IsAny<CancellationToken>())).ReturnsAsync((Enrollment?)null);

        var ex = await Should.ThrowAsync<NotFoundException>(() => _handler.Handle(cmd, default));
        ex.Message.ShouldBe("Student enrollment not found.");
    }

    private sealed class DummyLease : IAsyncDisposable { public ValueTask DisposeAsync() => ValueTask.CompletedTask; }
}



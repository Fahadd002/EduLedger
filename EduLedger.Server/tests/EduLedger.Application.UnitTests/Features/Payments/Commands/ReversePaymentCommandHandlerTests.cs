using Autofac.Extras.Moq;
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

public class ReversePaymentCommandHandlerTests
{
    private AutoMock _mock = null!;
    private ReversePaymentCommandHandler _handler = null!;
    private Mock<IApplicationUnitOfWork> _mockUow = null!;
    private Mock<IPaymentRepository> _mockPaymentRepo = null!;
    private Mock<IEnrollmentRepository> _mockEnrollmentRepo = null!;
    private Mock<IPaymentReversalRepository> _mockReversalRepo = null!;
    private Mock<IIdempotencyRepository> _mockIdempotencyRepo = null!;
    private Mock<ICacheService> _mockCache = null!;

    [OneTimeSetUp] public void OneTimeSetUp() => _mock = AutoMock.GetLoose();
    [OneTimeTearDown] public void OneTimeTearDown() => _mock?.Dispose();
    [SetUp]
    public void Setup()
    {
        _mockUow = _mock.Mock<IApplicationUnitOfWork>();
        _mockPaymentRepo = _mock.Mock<IPaymentRepository>();
        _mockEnrollmentRepo = _mock.Mock<IEnrollmentRepository>();
        _mockReversalRepo = _mock.Mock<IPaymentReversalRepository>();
        _mockIdempotencyRepo = _mock.Mock<IIdempotencyRepository>();
        _mockCache = _mock.Mock<ICacheService>();
        _mock.Mock<ILogger<ReversePaymentCommandHandler>>();
        _handler = _mock.Create<ReversePaymentCommandHandler>();
    }
    [TearDown]
    public void TearDown() { _mockPaymentRepo.Reset(); _mockEnrollmentRepo.Reset(); _mockReversalRepo.Reset(); _mockIdempotencyRepo.Reset(); _mockUow.Reset(); _mockCache.Reset(); }

    private void Wire()
    {
        _mockUow.SetupGet(x => x.PaymentRepository).Returns(_mockPaymentRepo.Object);
        _mockUow.SetupGet(x => x.EnrollmentRepository).Returns(_mockEnrollmentRepo.Object);
        _mockUow.SetupGet(x => x.PaymentReversalRepository).Returns(_mockReversalRepo.Object);
        _mockUow.SetupGet(x => x.IdempotencyRepository).Returns(_mockIdempotencyRepo.Object);
    }

    private static ReversePaymentCommand ValidCommand(Guid? paymentId = null) => new()
    {
        PaymentId = paymentId ?? Guid.NewGuid(),
        Reason = "Duplicate",
        IdempotencyKey = Guid.NewGuid().ToString()
    };

    private void SetupCommon(ReversePaymentCommand cmd, Guid studentId)
    {
        Wire();
        _mockCache.Setup(x => x.TryGetAsync<PaymentReversalResultDTO>(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((false, (PaymentReversalResultDTO?)null));
        _mockPaymentRepo.Setup(x => x.GetStudentIdByPaymentIdAsync(cmd.PaymentId, It.IsAny<CancellationToken>())).ReturnsAsync(studentId);
        _mockCache.Setup(x => x.TryAcquireLockAsync(It.IsAny<string>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>())).ReturnsAsync((IAsyncDisposable?)new DummyLease());
        _mockCache.Setup(x => x.TrySetAsync(It.IsAny<string>(), It.IsAny<PaymentReversalResultDTO>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _mockUow.Setup(x => x.BeginTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockUow.Setup(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockUow.Setup(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _mockUow.Setup(x => x.SaveAsync(It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    }

    [Test]
    public async Task Handle_Valid_ReversesPayment()
    {
        var cmd = ValidCommand();
        var studentId = Guid.NewGuid();
        var enrollment = new Enrollment { Id = Guid.NewGuid(), StudentId = studentId, TotalPayable = 5000, Payments = new List<Payment>() };
        var payment = new Payment { Id = cmd.PaymentId, EnrollmentId = enrollment.Id, Enrollment = enrollment, Amount = 1000, ReceiptNumber = "0010000001" };
        enrollment.Payments.Add(payment);
        SetupCommon(cmd, studentId);
        _mockIdempotencyRepo.Setup(x => x.TryCreateAsync(cmd.IdempotencyKey!, "reverse-payment", It.IsAny<CancellationToken>()))
            .ReturnsAsync((new IdempotencyRecord { Key = cmd.IdempotencyKey!, Operation = "reverse-payment" }, true));
        _mockPaymentRepo.Setup(x => x.GetByIdWithDetailsAsync(cmd.PaymentId, It.IsAny<CancellationToken>())).ReturnsAsync(payment);
        _mockEnrollmentRepo.Setup(x => x.GetLatestByStudentIdWithPaymentsAsync(studentId, It.IsAny<CancellationToken>())).ReturnsAsync(enrollment);
        _mockReversalRepo.Setup(x => x.AddAsync(It.IsAny<PaymentReversal>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        var result = await _handler.Handle(cmd, default);

        this.ShouldSatisfyAllConditions(
            () => result.PaymentId.ShouldBe(cmd.PaymentId),
            () => result.Amount.ShouldBe(1000),
            () => result.TotalPaid.ShouldBe(0),
            () => result.CurrentDue.ShouldBe(5000),
            () => result.Reason.ShouldBe("Duplicate"),
            () => _mockReversalRepo.Verify(x => x.AddAsync(It.IsAny<PaymentReversal>(), It.IsAny<CancellationToken>()), Times.Once),
            () => _mockUow.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Once)
        );
    }

    [Test]
    public async Task Handle_AlreadyReversed_ThrowsConflict()
    {
        var cmd = ValidCommand();
        var studentId = Guid.NewGuid();
        var enrollment = new Enrollment { Id = Guid.NewGuid(), StudentId = studentId, TotalPayable = 5000, Payments = new List<Payment>() };
        var payment = new Payment { Id = cmd.PaymentId, EnrollmentId = enrollment.Id, Enrollment = enrollment, Amount = 1000, ReceiptNumber = "0010000001", Reversal = new PaymentReversal { Id = Guid.NewGuid() } };
        SetupCommon(cmd, studentId);
        _mockIdempotencyRepo.Setup(x => x.TryCreateAsync(cmd.IdempotencyKey!, "reverse-payment", It.IsAny<CancellationToken>()))
            .ReturnsAsync((new IdempotencyRecord { Key = cmd.IdempotencyKey!, Operation = "reverse-payment" }, true));
        _mockPaymentRepo.Setup(x => x.GetByIdWithDetailsAsync(cmd.PaymentId, It.IsAny<CancellationToken>())).ReturnsAsync(payment);
        _mockEnrollmentRepo.Setup(x => x.GetLatestByStudentIdWithPaymentsAsync(studentId, It.IsAny<CancellationToken>())).ReturnsAsync(enrollment);

        var ex = await Should.ThrowAsync<ConflictException>(() => _handler.Handle(cmd, default));
        ex.Message.ShouldBe("Payment is already reversed.");
        _mockUow.Verify(x => x.RollbackTransactionAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Handle_MissingReason_Throws()
    {
        var cmd = ValidCommand();
        cmd.Reason = " ";
        var ex = await Should.ThrowAsync<ArgumentException>(() => _handler.Handle(cmd, default));
        ex.Message.ShouldBe("Reversal reason is required.");
    }

    [Test]
    public async Task Handle_MissingIdempotencyKey_Throws()
    {
        var cmd = ValidCommand();
        cmd.IdempotencyKey = null;
        var ex = await Should.ThrowAsync<ArgumentException>(() => _handler.Handle(cmd, default));
        ex.Message.ShouldContain("Idempotency-Key");
    }

    [Test]
    public async Task Handle_PaymentNotFound_Throws()
    {
        Wire();
        var cmd = ValidCommand();
        _mockCache.Setup(x => x.TryGetAsync<PaymentReversalResultDTO>(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((false, (PaymentReversalResultDTO?)null));
        _mockPaymentRepo.Setup(x => x.GetStudentIdByPaymentIdAsync(cmd.PaymentId, It.IsAny<CancellationToken>())).ReturnsAsync((Guid?)null);

        var ex = await Should.ThrowAsync<NotFoundException>(() => _handler.Handle(cmd, default));
        ex.Message.ShouldBe("Payment not found.");
    }

    [Test]
    public async Task Handle_CachedResponse_ReturnsCached()
    {
        Wire();
        var cmd = ValidCommand();
        var cached = new PaymentReversalResultDTO { PaymentId = cmd.PaymentId, Amount = 1000 };
        _mockCache.Setup(x => x.TryGetAsync<PaymentReversalResultDTO>(It.IsAny<string>(), It.IsAny<CancellationToken>())).ReturnsAsync((true, cached));

        var result = await _handler.Handle(cmd, default);
        result.ShouldBeSameAs(cached);
        _mockPaymentRepo.Verify(x => x.GetStudentIdByPaymentIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task Handle_DuplicateIdempotencyKey_ReturnsStored()
    {
        var cmd = ValidCommand();
        var studentId = Guid.NewGuid();
        SetupCommon(cmd, studentId);
        var stored = new PaymentReversalResultDTO { PaymentId = cmd.PaymentId, Amount = 1000, ReceiptNumber = "0010000001" };
        var record = new IdempotencyRecord { Key = cmd.IdempotencyKey!, Operation = "reverse-payment", ResponseJson = JsonSerializer.Serialize(stored) };
        _mockIdempotencyRepo.Setup(x => x.TryCreateAsync(cmd.IdempotencyKey!, "reverse-payment", It.IsAny<CancellationToken>())).ReturnsAsync((record, false));

        var result = await _handler.Handle(cmd, default);

        result.ReceiptNumber.ShouldBe("0010000001");
        _mockReversalRepo.Verify(x => x.AddAsync(It.IsAny<PaymentReversal>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockUow.Verify(x => x.CommitTransactionAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    private sealed class DummyLease : IAsyncDisposable { public ValueTask DisposeAsync() => ValueTask.CompletedTask; }
}


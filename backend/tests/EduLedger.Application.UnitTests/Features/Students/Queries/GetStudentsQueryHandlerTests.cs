using Autofac.Extras.Moq;
using EduLedger.Application.Contracts;
using EduLedger.Application.Contracts.Repositories;
using EduLedger.Application.Features.Students.Query;
using EduLedger.Domain.DTOs;
using Moq;
using Shouldly;

namespace EduLedger.Application.UnitTests.Features.Students.Queries;

public class GetStudentsQueryHandlerTests
{
    private AutoMock _mock = null!;
    private GetStudentsQueryHandler _handler = null!;
    private Mock<IApplicationUnitOfWork> _mockUow = null!;
    private Mock<IStudentRepository> _mockRepo = null!;

    [OneTimeSetUp] public void OneTimeSetUp() => _mock = AutoMock.GetLoose();
    [OneTimeTearDown] public void OneTimeTearDown() => _mock?.Dispose();
    [SetUp] public void Setup() { _mockUow = _mock.Mock<IApplicationUnitOfWork>(); _mockRepo = _mock.Mock<IStudentRepository>(); _handler = _mock.Create<GetStudentsQueryHandler>(); }
    [TearDown] public void TearDown() { _mockRepo.Reset(); _mockUow.Reset(); }

    [Test]
    public async Task Handle_ReturnsStudents()
    {
        var query = new GetStudentsQuery { Name = "Rah", Mobile = "017" };
        var expected = new List<StudentListItemDTO> { new() { StudentId = Guid.NewGuid(), StudentName = "Rahim", Mobile = "0171" } };
        _mockUow.SetupGet(x => x.StudentRepository).Returns(_mockRepo.Object).Verifiable();
        _mockRepo.Setup(x => x.GetStudentsPagedAsync("Rah", "017", 1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync((expected, 1, 1))
            .Verifiable();

        var result = await _handler.Handle(query, default);

        result.Items.Count.ShouldBe(1);
        result.Items[0].StudentName.ShouldBe("Rahim");
        result.Total.ShouldBe(1);
        result.TotalDisplay.ShouldBe(1);
        _mockRepo.VerifyAll();
    }
}

public class GetStudentDetailsQueryHandlerTests
{
    private AutoMock _mock = null!;
    private GetStudentDetailsQueryHandler _handler = null!;
    private Mock<IApplicationUnitOfWork> _mockUow = null!;
    private Mock<IStudentRepository> _mockRepo = null!;

    [OneTimeSetUp] public void OneTimeSetUp() => _mock = AutoMock.GetLoose();
    [OneTimeTearDown] public void OneTimeTearDown() => _mock?.Dispose();
    [SetUp] public void Setup() { _mockUow = _mock.Mock<IApplicationUnitOfWork>(); _mockRepo = _mock.Mock<IStudentRepository>(); _handler = _mock.Create<GetStudentDetailsQueryHandler>(); }
    [TearDown] public void TearDown() { _mockRepo.Reset(); _mockUow.Reset(); }

    [Test]
    public async Task Handle_Found_ReturnsDetails()
    {
        var id = Guid.NewGuid();
        var dto = new StudentDetailsDTO { StudentId = id, FullName = "Rahim" };
        _mockUow.SetupGet(x => x.StudentRepository).Returns(_mockRepo.Object);
        _mockRepo.Setup(x => x.GetStudentDetailsAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(dto).Verifiable();

        var result = await _handler.Handle(new GetStudentDetailsQuery { StudentId = id }, default);

        result.ShouldNotBeNull();
        result!.StudentId.ShouldBe(id);
        _mockRepo.VerifyAll();
    }

    [Test]
    public async Task Handle_NotFound_ReturnsNull()
    {
        var id = Guid.NewGuid();
        _mockUow.SetupGet(x => x.StudentRepository).Returns(_mockRepo.Object);
        _mockRepo.Setup(x => x.GetStudentDetailsAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((StudentDetailsDTO?)null);

        var result = await _handler.Handle(new GetStudentDetailsQuery { StudentId = id }, default);

        result.ShouldBeNull();
    }
}

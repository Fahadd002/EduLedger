using Cortex.Mediator.Queries;
using EduLedger.Application.Contracts;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Students.Query;

public class GetStudentDetailsQueryHandler : IQueryHandler<GetStudentDetailsQuery, StudentDetailsDTO?>
{
    private readonly IApplicationUnitOfWork _uow;
    public GetStudentDetailsQueryHandler(IApplicationUnitOfWork uow) { _uow = uow; }

    public async Task<StudentDetailsDTO?> Handle(GetStudentDetailsQuery query, CancellationToken cancellationToken)
    {
        return await _uow.StudentRepository.GetStudentDetailsAsync(query.StudentId, cancellationToken);
    }
}

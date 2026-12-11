using Cortex.Mediator.Queries;
using EduLedger.Application.Contracts;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Students.Query;

public class GetStudentsQueryHandler : IQueryHandler<GetStudentsQuery, IList<StudentListItemDTO>>
{
    private readonly IApplicationUnitOfWork _uow;
    public GetStudentsQueryHandler(IApplicationUnitOfWork uow) { _uow = uow; }

    public async Task<IList<StudentListItemDTO>> Handle(GetStudentsQuery query, CancellationToken cancellationToken)
    {
        return await _uow.StudentRepository.GetStudentsAsync(query.Name, query.Mobile, cancellationToken);
    }
}

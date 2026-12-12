using Cortex.Mediator.Queries;
using EduLedger.Application.Contracts;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Students.Query;

public class GetStudentsQueryHandler : IQueryHandler<GetStudentsQuery, (IList<StudentListItemDTO> Items, int Total, int TotalDisplay)>
{
    private readonly IApplicationUnitOfWork _unitOfWork;
    public GetStudentsQueryHandler(IApplicationUnitOfWork unitOfWork) { _unitOfWork = unitOfWork; }

    public async Task<(IList<StudentListItemDTO> Items, int Total, int TotalDisplay)> Handle(GetStudentsQuery query, CancellationToken cancellationToken)
    {
        return await _unitOfWork.StudentRepository.GetStudentsPagedAsync(query.Name, query.Mobile, query.PageIndex, query.PageSize, cancellationToken);
    }
}

using Cortex.Mediator.Queries;
using EduLedger.Application.Contracts;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Programs.Query;

public class GetAllProgramsQueryHandler : IQueryHandler<GetAllProgramsQuery, IList<ProgramDTO>>
{
    private readonly IApplicationUnitOfWork _uow;
    public GetAllProgramsQueryHandler(IApplicationUnitOfWork uow) { _uow = uow; }

    public async Task<IList<ProgramDTO>> Handle(GetAllProgramsQuery query, CancellationToken cancellationToken)
    {
        return await _uow.TrainingProgramRepository.GetAllWithCoursesAsync(cancellationToken);
    }
}

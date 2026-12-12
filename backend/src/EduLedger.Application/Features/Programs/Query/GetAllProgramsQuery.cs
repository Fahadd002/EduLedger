using Cortex.Mediator.Queries;
using EduLedger.Domain.DTOs;

namespace EduLedger.Application.Features.Programs.Query;

public class GetAllProgramsQuery : IQuery<IList<ProgramDTO>> { }

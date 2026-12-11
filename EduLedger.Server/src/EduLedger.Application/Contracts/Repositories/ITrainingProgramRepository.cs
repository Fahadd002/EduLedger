using EduLedger.Domain.Contracts;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;

namespace EduLedger.Application.Contracts.Repositories;

public interface ITrainingProgramRepository : IRepository<TrainingProgram, Guid>
{
    Task<bool> NameExistsAsync(string name, Guid? excludeId, CancellationToken cancellationToken);
    Task<IList<ProgramDTO>> GetAllWithCoursesAsync(CancellationToken cancellationToken);
    Task<TrainingProgram?> GetByIdWithCoursesAsync(Guid id, CancellationToken cancellationToken);
}


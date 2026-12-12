using EduLedger.Domain.Contracts;
using EduLedger.Domain.DTOs;
using EduLedger.Domain.Entities;

namespace EduLedger.Application.Contracts.Repositories;

public interface IStudentRepository : IRepository<Student, Guid>
{
    Task<IList<StudentListItemDTO>> GetStudentsAsync(string? name, string? mobile, CancellationToken cancellationToken);
    Task<(IList<StudentListItemDTO> Items, int Total, int TotalDisplay)> GetStudentsPagedAsync(string? name, string? mobile, int pageIndex, int pageSize, CancellationToken cancellationToken);
    Task<StudentDetailsDTO?> GetStudentDetailsAsync(Guid studentId, CancellationToken cancellationToken);
}

using EduLedger.Application.Features.Branches.Query;
using EduLedger.Domain.Contracts;
using EduLedger.Domain.Entities;

namespace EduLedger.Application.Contracts.Repositories;

public interface IBranchRepository : IRepository<Branch, Guid>
{
    Task<bool> IsDuplicateBranchName(string name, Guid? id, CancellationToken cancellationToken);
    Task<(short BranchNumber, string? Code)> GetLastBranchIdentity(CancellationToken cancellationToken);
    Task<IList<EduLedger.Domain.DTOs.PagedBranchListDTO>> GetAllBranches(CancellationToken cancellationToken);
    Task<(IList<EduLedger.Domain.DTOs.PagedBranchListDTO> data, int total, int totalDisplay)> GetPagedBranches(GetAllBranchByPagingQuery query, CancellationToken cancellationToken);
}
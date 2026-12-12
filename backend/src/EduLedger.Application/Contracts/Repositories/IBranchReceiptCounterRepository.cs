using EduLedger.Domain.Entities;

namespace EduLedger.Application.Contracts.Repositories;

public interface IBranchReceiptCounterRepository
{
    Task<long> GetNextReceiptNumberAsync(Guid branchId, CancellationToken cancellationToken);
}

using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class BranchReceiptCounterRepository : IBranchReceiptCounterRepository
{
    private readonly ApplicationDbContext _dbContext;

    public BranchReceiptCounterRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<long> GetNextReceiptNumberAsync(Guid branchId, CancellationToken cancellationToken)
    {
        var counter = await _dbContext.BranchReceiptCounters
            .FirstOrDefaultAsync(x => x.BranchId == branchId, cancellationToken);

        if (counter is null)
        {
            counter = new BranchReceiptCounter
            {
                BranchId = branchId,
                LastIssuedNumber = 1,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            await _dbContext.BranchReceiptCounters.AddAsync(counter, cancellationToken);
        }
        else
        {
            counter.LastIssuedNumber += 1;
            counter.UpdatedAt = DateTimeOffset.UtcNow;
        }

        return counter.LastIssuedNumber;
    }
}

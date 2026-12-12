using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class IdempotencyRepository : IIdempotencyRepository
{
    private readonly ApplicationDbContext _dbContext;

    public IdempotencyRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(IdempotencyRecord? Record, bool Created)> TryCreateAsync(string key, string operation, CancellationToken cancellationToken)
    {
        var record = await _dbContext.IdempotencyRecords.FirstOrDefaultAsync(x => x.Key == key, cancellationToken);
        if (record is not null)
            return (record, false);

        record = new IdempotencyRecord
        {
            Key = key,
            Operation = operation,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.IdempotencyRecords.Add(record);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return (record, true);
        }
        catch (DbUpdateException)
        {
            _dbContext.Entry(record).State = EntityState.Detached;
            var existing = await _dbContext.IdempotencyRecords.FirstOrDefaultAsync(x => x.Key == key, cancellationToken);
            return (existing, false);
        }
    }
}

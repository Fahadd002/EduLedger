using EduLedger.Application.Contracts.Repositories;
using EduLedger.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EduLedger.Infrastructure.Data.Repositories;

public class IdempotencyRepository : IIdempotencyRepository
{
    private readonly ApplicationDbContext _db;

    public IdempotencyRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<(IdempotencyRecord? Record, bool Created)> TryCreateAsync(string key, string operation, CancellationToken cancellationToken)
    {
        var record = await _db.IdempotencyRecords.FirstOrDefaultAsync(x => x.Key == key, cancellationToken);
        if (record is not null)
            return (record, false);

        record = new IdempotencyRecord
        {
            Key = key,
            Operation = operation,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _db.IdempotencyRecords.Add(record);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return (record, true);
        }
        catch (DbUpdateException)
        {
            _db.Entry(record).State = EntityState.Detached;
            var existing = await _db.IdempotencyRecords.FirstOrDefaultAsync(x => x.Key == key, cancellationToken);
            return (existing, false);
        }
    }
}

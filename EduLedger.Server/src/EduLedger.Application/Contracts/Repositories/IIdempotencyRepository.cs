using EduLedger.Domain.Entities;

namespace EduLedger.Application.Contracts.Repositories;

public interface IIdempotencyRepository
{
    Task<(IdempotencyRecord? Record, bool Created)> TryCreateAsync(string key, string operation, CancellationToken cancellationToken);
}

using EduLedger.Application.Contracts;
using EduLedger.Application.Exceptions;
using Microsoft.Extensions.Logging;

namespace EduLedger.Application.Common.Caching;

public static class DistributedLockHelper
{
    public static async Task<IAsyncDisposable?> TryAcquireOrUseDatabaseLockAsync(
        ICacheService cache,
        ILogger logger,
        string key,
        string conflictMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            var lease = await cache.TryAcquireLockAsync(key, TimeSpan.FromSeconds(10), cancellationToken);
            return lease ?? throw new ConflictException(conflictMessage);
        }
        catch (CacheUnavailableException exception)
        {
            logger.LogWarning(exception, "Redis lock unavailable for {LockKey}; PostgreSQL locking remains authoritative.", key);
            return null;
        }
    }
}

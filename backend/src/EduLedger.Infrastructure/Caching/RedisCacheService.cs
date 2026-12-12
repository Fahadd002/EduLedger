using System.Text.Json;
using EduLedger.Application.Contracts;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace EduLedger.Infrastructure.Caching;

public sealed class RedisCacheService(
    IConnectionMultiplexer redis,
    ILogger<RedisCacheService> logger) : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private const string InstancePrefix = "EduLedger:";
    private const string ReleaseScript =
        "if redis.call('GET', KEYS[1]) == ARGV[1] then return redis.call('DEL', KEYS[1]) else return 0 end";

    public async Task<(bool Available, T? Value)> TryGetAsync<T>(
        string key,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var value = await redis.GetDatabase()
                .StringGetAsync(Prefix(key))
                .WaitAsync(cancellationToken);
            return (true, value.HasValue ? JsonSerializer.Deserialize<T>(value.ToString(), JsonOptions) : default);
        }
        catch (RedisException exception)
        {
            logger.LogWarning(exception, "Redis read failed for cache key {CacheKey}.", key);
            return (false, default);
        }
    }

    public async Task<bool> TrySetAsync<T>(
        string key,
        T value,
        TimeSpan expiration,
        CancellationToken cancellationToken = default)
    {
        if (expiration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(expiration), "Cache expiration must be greater than zero.");

        try
        {
            var serializedData = JsonSerializer.Serialize(value, JsonOptions);
            return await redis.GetDatabase()
                .StringSetAsync(Prefix(key), serializedData, expiration)
                .WaitAsync(cancellationToken);
        }
        catch (RedisException exception)
        {
            logger.LogWarning(exception, "Redis write failed for cache key {CacheKey}.", key);
            return false;
        }
    }

    public async Task<bool> TryRemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            return await redis.GetDatabase()
                .KeyDeleteAsync(Prefix(key))
                .WaitAsync(cancellationToken);
        }
        catch (RedisException exception)
        {
            logger.LogWarning(exception, "Redis invalidation failed for cache key {CacheKey}.", key);
            return false;
        }
    }

    public async Task<IAsyncDisposable?> TryAcquireLockAsync(
        string key,
        TimeSpan expiration,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (expiration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(expiration), "Lock expiration must be greater than zero.");

        try
        {
            var database = redis.GetDatabase();
            var token = Guid.NewGuid().ToString("N");
            var acquired = await database.StringSetAsync(
                Prefix(key),
                token,
                expiration,
                When.NotExists).WaitAsync(cancellationToken);

            return acquired ? new RedisLockLease(database, Prefix(key), token, logger) : null;
        }
        catch (RedisException exception)
        {
            throw new EduLedger.Application.Exceptions.CacheUnavailableException(
                "Redis lock operation failed.",
                exception);
        }
    }

    private static RedisKey Prefix(string key) => InstancePrefix + key;

    private sealed class RedisLockLease(
        IDatabase database,
        RedisKey key,
        RedisValue token,
        ILogger logger) : IAsyncDisposable
    {
        private int _released;

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _released, 1) != 0)
                return;

            try
            {
                await database.ScriptEvaluateAsync(ReleaseScript, new[] { key }, new[] { token });
            }
            catch (RedisException exception)
            {
                logger.LogWarning(exception, "Could not release Redis lock {LockKey}; it will expire automatically.", key);
            }
        }
    }
}

namespace EduLedger.Application.Contracts;

public interface ICacheService
{
    Task<(bool Available, T? Value)> TryGetAsync<T>(string key, CancellationToken cancellationToken = default);

    Task<bool> TrySetAsync<T>(
        string key,
        T value,
        TimeSpan expiration,
        CancellationToken cancellationToken = default);

    Task<bool> TryRemoveAsync(string key, CancellationToken cancellationToken = default);

    Task<IAsyncDisposable?> TryAcquireLockAsync(
        string key,
        TimeSpan expiration,
        CancellationToken cancellationToken = default);
}

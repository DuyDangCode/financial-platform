namespace FinancialPlatform.Infrastructure.Caching;

public sealed class NullCacheStore : ICacheStore
{
    public static readonly NullCacheStore Instance = new();

    private NullCacheStore() { }

    public Task<string?> GetStringAsync(string key, CancellationToken cancellationToken = default)
        => Task.FromResult<string?>(null);

    public Task SetStringAsync(string key, string value, TimeSpan ttl, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task RemoveManyAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
        => Task.CompletedTask;

    public Task<bool> PingAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(false);
}

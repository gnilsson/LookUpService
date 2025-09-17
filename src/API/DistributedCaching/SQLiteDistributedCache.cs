using Microsoft.Extensions.Caching.Distributed;
using System.Collections.Concurrent;

namespace API.DistributedCaching;

public sealed class SQLiteDistributedCache : IDistributedCache
{
    private sealed class Releaser : IDisposable, IAsyncDisposable
    {
        private readonly Action _release;
        private bool _disposed;

        public Releaser(Action release) => _release = release;

        public void Dispose()
        {
            if (!_disposed)
            {
                _release();
                _disposed = true;
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }

    private readonly static ConcurrentDictionary<string, SemaphoreSlim> s_keyLocks = new();
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<SQLiteDistributedCache> _logger;

    public SQLiteDistributedCache(IServiceProvider serviceProvider, ILogger<SQLiteDistributedCache> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
    {
        await using var scope = _serviceProvider.CreateAsyncScope();
        await using var context = scope.ServiceProvider.GetRequiredService<CacheDbContext>();
        await using var keyLock = await AcquireKeyLockAsync(key, token);

        var now = DateTimeOffset.UtcNow;
        var entry = await context.CacheEntries.FindAsync([key], cancellationToken: token);

        if (entry is null) return null;

        if (now.ToUnixTimeSeconds() > entry.AbsoluteExpiration)
        {
            context.CacheEntries.Remove(entry);
            await context.SaveChangesAsync(token);

            _logger.LogDebug("Cache entry expired for key: {Key}", key);
            return null;
        }

        if (entry.SlidingExpiration.HasValue)
        {
            var newExpiration = now.AddSeconds(entry.SlidingExpiration.Value);
            entry.AbsoluteExpiration = newExpiration.ToUnixTimeSeconds();
            await context.SaveChangesAsync(token);

            _logger.LogDebug("Sliding expiration updated for key: {Key}", key);
        }

        _logger.LogDebug("Cache hit for key: {Key}", key);
        return entry.Value;
    }

    public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    {
        await using var scope = _serviceProvider.CreateAsyncScope();
        await using var context = scope.ServiceProvider.GetRequiredService<CacheDbContext>();
        await using var keyLock = await AcquireKeyLockAsync(key, token);

        var absoluteExpiration = CalculateAbsoluteExpiration(options);
        var slidingExpiration = (long?)(options.SlidingExpiration?.TotalSeconds ?? DefaultCacheTimers.SlidingExpiration.TotalSeconds);

        var entry = await context.CacheEntries.FindAsync([key], cancellationToken: token);

        if (entry is not null)
        {
            entry.Value = value;
            entry.AbsoluteExpiration = absoluteExpiration;
            entry.SlidingExpiration = slidingExpiration;

            await context.SaveChangesAsync(token);
            _logger.LogDebug("Cache updated for key: {Key}", key);
            return;
        }

        context.CacheEntries.Add(new CacheEntry
        {
            Key = key,
            Value = value,
            AbsoluteExpiration = absoluteExpiration,
            SlidingExpiration = slidingExpiration,
        });

        await context.SaveChangesAsync(token);
        _logger.LogDebug("Cache set for key: {Key}", key);
    }

    public async Task RefreshAsync(string key, CancellationToken token = default)
    {
        await using var scope = _serviceProvider.CreateAsyncScope();
        await using var context = scope.ServiceProvider.GetRequiredService<CacheDbContext>();
        await using var keyLock = await AcquireKeyLockAsync(key, token);

        var entry = await context.CacheEntries.FindAsync([key], cancellationToken: token);
        if (entry is null) return;

        if (entry.SlidingExpiration.HasValue)
        {
            var newExpiration = DateTimeOffset.UtcNow.AddSeconds(entry.SlidingExpiration.Value);
            entry.AbsoluteExpiration = newExpiration.ToUnixTimeSeconds();

            await context.SaveChangesAsync(token);
            _logger.LogDebug("Refreshed sliding expiration for key: {Key}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken token = default)
    {
        await using var scope = _serviceProvider.CreateAsyncScope();
        await using var context = scope.ServiceProvider.GetRequiredService<CacheDbContext>();
        await using var keyLock = await AcquireKeyLockAsync(key, token);

        var entry = await context.CacheEntries.FindAsync([key], cancellationToken: token);
        if (entry is null) return;

        context.CacheEntries.Remove(entry);
        await context.SaveChangesAsync(token);
        _logger.LogDebug("Cache removed for key: {Key}", key);
    }

    private static async Task<IAsyncDisposable> AcquireKeyLockAsync(string key, CancellationToken token)
    {
        var semaphore = s_keyLocks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(token);

        return new Releaser(() =>
        {
            semaphore.Release();
            if (semaphore.CurrentCount == 1)
            {
                s_keyLocks.TryRemove(key, out _);
            }
        });
    }

    private static long? CalculateAbsoluteExpiration(DistributedCacheEntryOptions options)
    {
        return options switch
        {
            { AbsoluteExpiration: not null }
                => options.AbsoluteExpiration.Value.ToUnixTimeSeconds(),

            { AbsoluteExpirationRelativeToNow: not null }
                => DateTimeOffset.UtcNow.Add(options.AbsoluteExpirationRelativeToNow.Value).ToUnixTimeSeconds(),

            _ => DateTimeOffset.UtcNow.Add(DefaultCacheTimers.AbsoluteExpiration).ToUnixTimeSeconds(),
        };
    }

    public byte[]? Get(string key)
    {
        throw new NotSupportedException("Use GetAsync instead");
    }

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
    {
        throw new NotSupportedException("Use SetAsync instead.");
    }

    public void Refresh(string key)
    {
        throw new NotSupportedException("Use RefreshAsync instead");
    }

    public void Remove(string key)
    {
        throw new NotSupportedException("Use RemoveAsync instead");
    }
}

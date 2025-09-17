using API.DistributedCaching;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Moq;

namespace Tests;

public sealed class SQLiteDistrubtedCacheTests : IClassFixture<UnitTestsFixture>
{
    private readonly SQLiteDistributedCache _cache;
    private readonly CacheDbContext _cacheDbContext;

    public SQLiteDistrubtedCacheTests(UnitTestsFixture fixture)
    {
        _cacheDbContext = fixture.DbContext;
        _cache = new SQLiteDistributedCache(fixture.ServiceProvider, Mock.Of<ILogger<SQLiteDistributedCache>>());
    }

    [Fact]
    public async Task SetAsync_then_GetAsync_returns_identical_value()
    {
        // Arrange
        var key = "test-key";
        var value = new byte[] { 1, 2, 3, 4, 5 };
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        };

        // Act
        await _cache.SetAsync(key, value, options);
        var result = await _cache.GetAsync(key);

        // Assert
        result.Should().NotBeNull();
        value.Should().BeEquivalentTo(result);
    }

    [Fact]
    public async Task Concurrent_access_to_same_key_is_synchronized()
    {
        // Arrange
        var key = "concurrent-key";
        var value = new byte[] { 1, 2, 3 };
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
        };

        var concurrentTasks = 5;
        var completionCount = 0;

        // Act
        var tasks = new Task[concurrentTasks];
        for (int i = 0; i < concurrentTasks; i++)
        {
            tasks[i] = Task.Run(async () =>
            {
                await _cache.SetAsync(key, value, options);
                Interlocked.Increment(ref completionCount);
            });
        }

        await Task.WhenAll(tasks);

        // Assert
        concurrentTasks.Should().Be(completionCount);

        var entries = await _cacheDbContext.CacheEntries.CountAsync();
        entries.Should().Be(1);
    }
}

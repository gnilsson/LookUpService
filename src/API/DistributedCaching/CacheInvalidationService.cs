using Microsoft.EntityFrameworkCore;

namespace API.DistributedCaching;

public sealed class CacheInvalidationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CacheInvalidationService> _logger;

    public CacheInvalidationService(IServiceProvider serviceProvider, ILogger<CacheInvalidationService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Cache cleanup service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupExpiredEntriesAsync(stoppingToken);
                await Task.Delay(DefaultCacheTimers.CleanupInterval, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during cache cleanup");
            }
        }

        _logger.LogInformation("Cache cleanup service stopped");
    }

    private async Task CleanupExpiredEntriesAsync(CancellationToken token)
    {
        await using var scope = _serviceProvider.CreateAsyncScope();
        await using var context = scope.ServiceProvider.GetRequiredService<CacheDbContext>();

        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var removedCount = await context.CacheEntries
            .Where(e => now > e.AbsoluteExpiration)
            .ExecuteDeleteAsync(token);

        _logger.LogInformation("Removed {Count} expired cache entries", removedCount);
    }
}

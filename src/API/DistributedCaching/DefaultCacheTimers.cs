namespace API.DistributedCaching;

public static class DefaultCacheTimers
{
    public static TimeSpan  LocalExpiration { get; } = TimeSpan.FromMinutes(2);
    public static TimeSpan SlidingExpiration { get; } = TimeSpan.FromMinutes(10);
    public static TimeSpan AbsoluteExpiration { get; } = TimeSpan.FromHours(1);
    public static TimeSpan CleanupInterval { get; } = TimeSpan.FromHours(1);
}

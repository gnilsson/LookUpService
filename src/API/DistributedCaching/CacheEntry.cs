namespace API.DistributedCaching;

public sealed class CacheEntry
{
    public string Key { get; set; } = string.Empty;
    public byte[] Value { get; set; } = [];
    public long? AbsoluteExpiration { get; set; }
    public long? SlidingExpiration { get; set; }
}

namespace TIKSN.Data.Cache.Memory;

public sealed class SieveCacheOptions<TKey, TValue>
    where TKey : notnull
    where TValue : notnull
{
    public int? Capacity { get; set; }

    public Action<TKey, TValue>? Eviction { get; set; }
}

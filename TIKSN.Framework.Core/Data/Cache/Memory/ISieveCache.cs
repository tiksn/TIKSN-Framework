using System.Diagnostics.CodeAnalysis;
using LanguageExt;

namespace TIKSN.Data.Cache.Memory;

public interface ISieveCache<TKey, TValue>
    where TKey : notnull
    where TValue : notnull
{
    public ValueTask<Option<TValue>> FindOrCreateAsync(
        TKey key,
        Func<CancellationToken, ValueTask<Option<TValue>>> getFromSource,
        CancellationToken cancellationToken);

    public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value);
}

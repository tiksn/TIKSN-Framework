using System.Diagnostics.CodeAnalysis;
using DotNext.Runtime.Caching;
using LanguageExt;
using Microsoft.Extensions.Options;
using static LanguageExt.Prelude;

namespace TIKSN.Data.Cache.Memory;

public sealed class SieveCache<TKey, TValue> : ISieveCache<TKey, TValue>, IAsyncDisposable
    where TKey : notnull
    where TValue : notnull
{
    private readonly RandomAccessCache<TKey, TValue> cache;

    public SieveCache(IOptions<SieveCacheOptions<TKey, TValue>> options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var value = options.Value;
        if (value.Capacity is not > 0)
        {
            throw new ArgumentException("SIEVE cache capacity must be greater than zero.", nameof(options));
        }

        this.cache = new RandomAccessCache<TKey, TValue>(value.Capacity.Value)
        {
            Eviction = value.Eviction,
        };
    }

    public ValueTask DisposeAsync() => this.cache.DisposeAsync();

    public async ValueTask<Option<TValue>> FindOrCreateAsync(
        TKey key,
        Func<CancellationToken, ValueTask<Option<TValue>>> getFromSource,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(getFromSource);

        var session = await this.cache.ChangeAsync(key, cancellationToken).ConfigureAwait(false);
        await using (session.ConfigureAwait(false))
        {
#pragma warning disable VSTHRD103 // DotNext's held session exposes only synchronous cache reads.
            if (session.TryGetValue(out var cachedValue))
            {
                return Some(cachedValue);
            }
#pragma warning restore VSTHRD103

            var result = await getFromSource(cancellationToken).ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();

            _ = await result.IfSomeAsync(session.SetValue).ConfigureAwait(false);

            return result;
        }
    }

    public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (this.cache.TryRead(key, out var session))
        {
            using (session)
            {
                value = session.Value;
                return true;
            }
        }

        value = default;
        return false;
    }
}

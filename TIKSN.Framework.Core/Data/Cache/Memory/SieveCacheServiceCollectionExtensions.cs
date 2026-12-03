using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace TIKSN.Data.Cache.Memory;

public static class SieveCacheServiceCollectionExtensions
{
    public static IServiceCollection AddSieveCache<TKey, TValue>(
        this IServiceCollection services,
        Action<SieveCacheOptions<TKey, TValue>>? configureOptions = null)
        where TKey : notnull
        where TValue : notnull
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = services.AddOptions<SieveCacheOptions<TKey, TValue>>()
            .Validate(static value => value.Capacity is > 0, "SIEVE cache capacity must be greater than zero.");

        if (configureOptions is not null)
        {
            _ = options.Configure(configureOptions);
        }

        services.TryAddSingleton<ISieveCache<TKey, TValue>, SieveCache<TKey, TValue>>();
        return services;
    }
}

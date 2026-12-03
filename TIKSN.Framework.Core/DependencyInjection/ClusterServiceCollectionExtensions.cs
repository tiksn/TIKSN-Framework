using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TIKSN.Net.Cluster;

namespace TIKSN.DependencyInjection;

public static class ClusterServiceCollectionExtensions
{
    public static IServiceCollection AddFrameworkCluster(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<IClusterReadinessProbe, RaftClusterReadinessProbe>();

        return services;
    }
}

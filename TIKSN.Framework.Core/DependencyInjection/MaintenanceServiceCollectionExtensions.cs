using DotNext.Diagnostics;
using DotNext.Maintenance.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TIKSN.Maintenance;

namespace TIKSN.DependencyInjection;

public static class MaintenanceServiceCollectionExtensions
{
    public static IServiceCollection AddFrameworkMaintenanceServices(
        this IServiceCollection services,
        Action<FrameworkMaintenanceOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        return services.AddFrameworkMaintenanceServicesCore(configure,
            () => services.TryAddSingleton<IApplicationStatusProvider, CompositeApplicationStatusProvider>());
    }

    public static IServiceCollection AddFrameworkMaintenanceServices<TStatusProvider>(
        this IServiceCollection services,
        Action<FrameworkMaintenanceOptions> configure)
        where TStatusProvider : class, IApplicationStatusProvider
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        return services.AddFrameworkMaintenanceServicesCore(configure,
            () => services.TryAddSingleton<IApplicationStatusProvider, TStatusProvider>());
    }

    public static IServiceCollection AddFrameworkMaintenanceStatusProbe<TProbe>(
        this IServiceCollection services)
        where TProbe : class, IApplicationStatusProbe
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IApplicationStatusProbe, TProbe>());
        return services;
    }

    public static IServiceCollection AddFrameworkMaintenanceCommand(
        this IServiceCollection services,
        string name,
        Action<ApplicationMaintenanceCommand> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(configure);

        return services.RegisterMaintenanceCommand(name, configure);
    }

    private static IServiceCollection AddFrameworkMaintenanceServicesCore(
        this IServiceCollection services,
        Action<FrameworkMaintenanceOptions> configure,
        Action registerStatusProvider)
    {
        var options = new FrameworkMaintenanceOptions();
        configure(options);
        FrameworkMaintenanceOptionsValidator.Validate(options);

        _ = services.AddOptions<FrameworkMaintenanceOptions>()
            .Configure(configuredOptions =>
                configuredOptions.UnixDomainSocketPath = options.UnixDomainSocketPath)
            .Validate(FrameworkMaintenanceOptionsValidator.IsValid,
                "The Unix domain socket path must be specified and cannot contain a null character.")
            .ValidateOnStart();

        registerStatusProvider();
        _ = services.RegisterDefaultMaintenanceCommands();
        _ = services.UseApplicationMaintenanceInterface(options.UnixDomainSocketPath);

        return services;
    }
}

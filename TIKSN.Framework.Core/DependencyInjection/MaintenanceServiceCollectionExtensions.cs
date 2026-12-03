using System.Reflection;
using DotNext.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TIKSN.Maintenance;
using TIKSN.Shell;

namespace TIKSN.DependencyInjection;

public static class MaintenanceServiceCollectionExtensions
{
    public static IServiceCollection AddFrameworkMaintenanceServices(
        this IServiceCollection services,
        Action<FrameworkMaintenanceOptions> configure,
        params Assembly[] commandAssemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        ArgumentNullException.ThrowIfNull(commandAssemblies);

        return services.AddFrameworkMaintenanceServicesCore(configure, commandAssemblies,
            () => services.TryAddSingleton<IApplicationStatusProvider, CompositeApplicationStatusProvider>());
    }

    public static IServiceCollection AddFrameworkMaintenanceServices<TStatusProvider>(
        this IServiceCollection services,
        Action<FrameworkMaintenanceOptions> configure,
        params Assembly[] commandAssemblies)
        where TStatusProvider : class, IApplicationStatusProvider
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        ArgumentNullException.ThrowIfNull(commandAssemblies);

        return services.AddFrameworkMaintenanceServicesCore(configure, commandAssemblies,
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

    private static IServiceCollection AddFrameworkMaintenanceServicesCore(
        this IServiceCollection services,
        Action<FrameworkMaintenanceOptions> configure,
        Assembly[] commandAssemblies,
        Action registerStatusProvider)
    {
        foreach (var commandAssembly in commandAssemblies)
        {
            ArgumentNullException.ThrowIfNull(commandAssembly);
        }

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
        _ = services.AddLocalization();
        services.TryAddSingleton<IShellCommandEngine, ShellCommandEngine>();
        services.TryAddScoped<IShellCommandContext, ShellCommandContext>();
        services.TryAddSingleton<MaintenanceSocketConsoleService>();
        services.Replace(ServiceDescriptor.Singleton<IConsoleService>(
            serviceProvider => serviceProvider.GetRequiredService<MaintenanceSocketConsoleService>()));
        _ = services.AddHostedService<MaintenanceShellHost>(serviceProvider =>
            ActivatorUtilities.CreateInstance<MaintenanceShellHost>(serviceProvider, (object)commandAssemblies));

        return services;
    }
}

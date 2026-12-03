using System;
using System.Threading;
using System.Threading.Tasks;
using DotNext.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Shouldly;
using TIKSN.DependencyInjection;
using TIKSN.Maintenance;
using Xunit;

namespace TIKSN.Tests.Maintenance;

public sealed class MaintenanceServiceCollectionExtensionsTests
{
    [Fact]
    public void AddFrameworkMaintenanceServicesRegistersDotNextProviderAndValidatesPath()
    {
        var services = new ServiceCollection();

        services.AddFrameworkMaintenanceServices<TestStatusProvider>(options =>
            options.UnixDomainSocketPath = "maintenance.sock");

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IApplicationStatusProvider>().ShouldBeOfType<TestStatusProvider>();
        provider.GetRequiredService<IOptions<FrameworkMaintenanceOptions>>()
            .Value.UnixDomainSocketPath.ShouldBe("maintenance.sock");
    }

    [Fact]
    public void AddFrameworkMaintenanceServicesRejectsMissingSocketPath()
    {
        var services = new ServiceCollection();

        Should.Throw<OptionsValidationException>(() =>
            services.AddFrameworkMaintenanceServices<TestStatusProvider>(_ => { }));
    }

    [Fact]
    public void CompositeMaintenanceServicesAggregateRegisteredProbes()
    {
        var services = new ServiceCollection();
        services.AddFrameworkMaintenanceStatusProbe<TestApplicationStatusProbe>();
        services.AddFrameworkMaintenanceServices(options =>
            options.UnixDomainSocketPath = "maintenance.sock");

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IApplicationStatusProvider>()
            .ShouldBeOfType<CompositeApplicationStatusProvider>();
    }

    [Fact]
    public void CompositeMaintenanceServicesRejectEmptyProbeSetWhenResolved()
    {
        var services = new ServiceCollection();
        services.AddFrameworkMaintenanceServices(options =>
            options.UnixDomainSocketPath = "maintenance.sock");

        using var provider = services.BuildServiceProvider();
        Should.Throw<ArgumentException>(() =>
            provider.GetRequiredService<IApplicationStatusProvider>());
    }

}

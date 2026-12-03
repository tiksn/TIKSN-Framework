using System;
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
    public void AddFrameworkMaintenanceServicesRegistersStatusProviderAndValidatesPath()
    {
        var services = new ServiceCollection();

        _ = services.AddFrameworkMaintenanceServices<TestStatusProvider>(options =>
            options.UnixDomainSocketPath = "maintenance.sock");

        using var provider = services.BuildServiceProvider();
        _ = provider.GetRequiredService<IApplicationStatusProvider>().ShouldBeOfType<TestStatusProvider>();
        provider.GetRequiredService<IOptions<FrameworkMaintenanceOptions>>()
            .Value.UnixDomainSocketPath.ShouldBe("maintenance.sock");
    }

    [Fact]
    public void AddFrameworkMaintenanceServicesRejectsMissingSocketPath()
    {
        var services = new ServiceCollection();

        _ = Should.Throw<OptionsValidationException>(() =>
            services.AddFrameworkMaintenanceServices<TestStatusProvider>(_ => { }));
    }

    [Fact]
    public void CompositeMaintenanceServicesAggregateRegisteredProbes()
    {
        var services = new ServiceCollection();
        _ = services.AddFrameworkMaintenanceStatusProbe<TestApplicationStatusProbe>();
        _ = services.AddFrameworkMaintenanceServices(options =>
            options.UnixDomainSocketPath = "maintenance.sock");

        using var provider = services.BuildServiceProvider();
        _ = provider.GetRequiredService<IApplicationStatusProvider>()
            .ShouldBeOfType<CompositeApplicationStatusProvider>();
    }

    [Fact]
    public void CompositeMaintenanceServicesRejectEmptyProbeSetWhenResolved()
    {
        var services = new ServiceCollection();
        _ = services.AddFrameworkMaintenanceServices(options =>
            options.UnixDomainSocketPath = "maintenance.sock");

        using var provider = services.BuildServiceProvider();
        _ = Should.Throw<ArgumentException>(provider.GetRequiredService<IApplicationStatusProvider>);
    }
}

using System;
using System.Collections.Generic;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TIKSN.DependencyInjection;
using TIKSN.Integration.Messages;
using TIKSN.Tests.Integration.Messages;
using Xunit;

namespace TIKSN.Tests.DependencyInjection;

public class MediatRServiceConfigurationExtensionsTests
{
    [Fact]
    public void AddTenantPipelineBehaviors_CanResolveBehaviorForTenantRequest()
    {
        var configuration = new MediatRServiceConfiguration();
        _ = configuration.AddTenantPipelineBehaviors();
        var services = new ServiceCollection();
        ((ICollection<ServiceDescriptor>)services).Add(configuration.BehaviorsToRegister[0]);
        using var serviceProvider = services.BuildServiceProvider();

        var behavior = serviceProvider
            .GetRequiredService<IPipelineBehavior<TenantRequestBehaviorTests.RefTenantCommand, Unit>>();

        _ = behavior.ShouldNotBeNull();
    }

    [Fact]
    public void AddTenantPipelineBehaviors_NullConfiguration_ThrowsArgumentNullException()
    {
        MediatRServiceConfiguration? configuration = null;

        _ = Should.Throw<ArgumentNullException>(() => configuration!.AddTenantPipelineBehaviors());
    }

    [Fact]
    public void AddTenantPipelineBehaviors_RegistersOpenTenantRequestBehavior()
    {
        var configuration = new MediatRServiceConfiguration();

        var result = configuration.AddTenantPipelineBehaviors();

        result.ShouldBeSameAs(configuration);
        configuration.BehaviorsToRegister.Count.ShouldBe(1);
        configuration.BehaviorsToRegister[0].ImplementationType.ShouldBe(typeof(TenantRequestPipelineBehavior<,>));
    }
}

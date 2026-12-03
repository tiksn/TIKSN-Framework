using System;
using System.Threading;
using System.Threading.Tasks;
using Shouldly;
using TIKSN.Maintenance;
using Xunit;

namespace TIKSN.Tests.Maintenance;

public sealed class CompositeApplicationStatusProviderTests
{
    [Fact]
    public async Task ProbeAggregationFailsWhenAnyContributorFails()
    {
        var provider = new CompositeApplicationStatusProvider(
        [
            new TestApplicationStatusProbe(readiness: true, liveness: true, startup: true),
            new TestApplicationStatusProbe(readiness: false, liveness: true, startup: true),
        ]);

        (await provider.ReadinessProbeAsync(CancellationToken.None)).ShouldBeFalse();
        (await provider.LivenessProbeAsync(CancellationToken.None)).ShouldBeTrue();
        (await provider.StartupProbeAsync(CancellationToken.None)).ShouldBeTrue();
    }

    [Fact]
    public void CompositeProviderRejectsEmptyProbeSet()
    {
        Should.Throw<ArgumentException>(() => new CompositeApplicationStatusProvider([]));
    }

}

using System.Threading;
using System.Threading.Tasks;
using DotNext.Diagnostics;

namespace TIKSN.Tests.Maintenance;

internal sealed class TestStatusProvider : IApplicationStatusProvider
{
    public Task<bool> ReadinessProbeAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(true);
    }

    public Task<bool> LivenessProbeAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(true);
    }

    public Task<bool> StartupProbeAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(true);
    }
}

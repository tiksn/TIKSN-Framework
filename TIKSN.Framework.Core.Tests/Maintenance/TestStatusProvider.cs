using System.Threading;
using System.Threading.Tasks;
using DotNext.Diagnostics;

namespace TIKSN.Tests.Maintenance;

internal sealed class TestStatusProvider : IApplicationStatusProvider
{
    public Task<bool> LivenessProbeAsync(CancellationToken cancellationToken) => Task.FromResult(true);

    public Task<bool> ReadinessProbeAsync(CancellationToken cancellationToken) => Task.FromResult(true);

    public Task<bool> StartupProbeAsync(CancellationToken cancellationToken) => Task.FromResult(true);
}

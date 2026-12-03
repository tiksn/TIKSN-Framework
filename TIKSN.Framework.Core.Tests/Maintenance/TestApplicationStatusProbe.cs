using System.Threading;
using System.Threading.Tasks;
using TIKSN.Maintenance;

namespace TIKSN.Tests.Maintenance;

internal sealed class TestApplicationStatusProbe(
    bool readiness = true,
    bool liveness = true,
    bool startup = true) : IApplicationStatusProbe
{
    public Task<bool> ReadinessProbeAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(readiness);
    }

    public Task<bool> LivenessProbeAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(liveness);
    }

    public Task<bool> StartupProbeAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(startup);
    }
}

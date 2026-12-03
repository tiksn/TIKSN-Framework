namespace TIKSN.Maintenance;

public interface IApplicationStatusProbe
{
    public Task<bool> ReadinessProbeAsync(CancellationToken cancellationToken);

    public Task<bool> LivenessProbeAsync(CancellationToken cancellationToken);

    public Task<bool> StartupProbeAsync(CancellationToken cancellationToken);
}

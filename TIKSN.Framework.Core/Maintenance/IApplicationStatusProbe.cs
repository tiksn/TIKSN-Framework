namespace TIKSN.Maintenance;

public interface IApplicationStatusProbe
{
    Task<bool> ReadinessProbeAsync(CancellationToken cancellationToken);

    Task<bool> LivenessProbeAsync(CancellationToken cancellationToken);

    Task<bool> StartupProbeAsync(CancellationToken cancellationToken);
}

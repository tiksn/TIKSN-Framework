using DotNext.Diagnostics;

namespace TIKSN.Maintenance;

public sealed class CompositeApplicationStatusProvider : IApplicationStatusProvider
{
    private readonly IApplicationStatusProbe[] probes;

    public CompositeApplicationStatusProvider(IEnumerable<IApplicationStatusProbe> probes)
    {
        ArgumentNullException.ThrowIfNull(probes);

        this.probes = [.. probes];
        if (this.probes.Length == 0)
        {
            throw new ArgumentException("At least one application status probe must be registered.", nameof(probes));
        }
    }

    public Task<bool> LivenessProbeAsync(CancellationToken token) => this.AggregateAsync(static (probe, token) =>
                                                                              probe.LivenessProbeAsync(token), token);

    public Task<bool> ReadinessProbeAsync(CancellationToken token) => this.AggregateAsync(static (probe, token) =>
                                                                               probe.ReadinessProbeAsync(token), token);

    public Task<bool> StartupProbeAsync(CancellationToken token) => this.AggregateAsync(static (probe, token) =>
                                                                             probe.StartupProbeAsync(token), token);

    private async Task<bool> AggregateAsync(
        Func<IApplicationStatusProbe, CancellationToken, Task<bool>> probe,
        CancellationToken cancellationToken)
    {
        var results = await Task.WhenAll(this.probes.Select(statusProbe => probe(statusProbe, cancellationToken)))
            .ConfigureAwait(false);
        return results.All(static result => result);
    }
}

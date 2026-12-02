using DotNext.Net.Cluster.Consensus.Raft;

namespace TIKSN.Net.Cluster;

public interface IClusterReadinessProbe
{
    Task WaitUntilReadyAsync(CancellationToken cancellationToken);
}

public sealed class RaftClusterReadinessProbe : IClusterReadinessProbe
{
    private readonly IRaftCluster cluster;

    public RaftClusterReadinessProbe(IRaftCluster cluster)
    {
        ArgumentNullException.ThrowIfNull(cluster);
        this.cluster = cluster;
    }

    public Task WaitUntilReadyAsync(CancellationToken cancellationToken)
    {
        return this.cluster.Readiness.WaitAsync(cancellationToken);
    }
}

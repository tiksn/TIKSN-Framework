namespace TIKSN.Net.Cluster;

public interface IClusterReadinessProbe
{
    public Task WaitUntilReadyAsync(CancellationToken cancellationToken);
}

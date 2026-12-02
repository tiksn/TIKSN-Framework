namespace TIKSN.Net.Cluster;

public interface IClusterReadinessProbe
{
    Task WaitUntilReadyAsync(CancellationToken cancellationToken);
}

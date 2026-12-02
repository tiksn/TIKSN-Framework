using System.Threading;
using System.Threading.Tasks;
using DotNext.Net.Cluster.Consensus.Raft;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using TIKSN.DependencyInjection;
using TIKSN.Net.Cluster;
using Xunit;

namespace TIKSN.Tests.Cluster;

public sealed class ClusterServiceCollectionExtensionsTests
{
    [Fact]
    public async Task AddFrameworkClusterRegistersRaftReadinessProbe()
    {
        var readiness = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var raftCluster = Substitute.For<IRaftCluster>();
        raftCluster.Readiness.Returns(readiness.Task);
        var services = new ServiceCollection();
        services.AddSingleton(raftCluster);
        services.AddFrameworkCluster();
        using var provider = services.BuildServiceProvider();

        var probe = provider.GetRequiredService<IClusterReadinessProbe>();
        var wait = probe.WaitUntilReadyAsync(CancellationToken.None);

        wait.IsCompleted.ShouldBeFalse();
        readiness.SetResult();
        await wait;
    }
}

using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DotNext.Maintenance.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shouldly;
using TIKSN.DependencyInjection;
using Xunit;

namespace TIKSN.Tests.Maintenance;

public sealed class MaintenanceCommandIntegrationTests
{
    [Fact]
    public async Task RegisteredCommandCanBeInvokedThroughMaintenanceSocket()
    {
        var socketPath = Path.Combine(Path.GetTempPath(), $"tiksn-ami-{Guid.NewGuid():N}.sock");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var commandExecuted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        using var host = new HostBuilder()
            .ConfigureServices(services =>
            {
                services.AddFrameworkMaintenanceServices<TestStatusProvider>(options =>
                    options.UnixDomainSocketPath = socketPath);
                services.AddFrameworkMaintenanceCommand("integration", command =>
                    command.SetAction(async (session, _, cancellationToken) =>
                    {
                        await session.ResponseWriter.WriteAsync("command executed", cancellationToken);
                        commandExecuted.SetResult();
                    }));
            })
            .Build();

        try
        {
            await host.StartAsync(timeout.Token);

            using var client = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            await client.ConnectAsync(new UnixDomainSocketEndPoint(socketPath), timeout.Token);
            await client.SendAsync(
                Encoding.UTF8.GetBytes("integration"),
                SocketFlags.None,
                timeout.Token);
            client.Shutdown(SocketShutdown.Send);

            var responseBuffer = new byte[128];
            var responseLength = await client.ReceiveAsync(responseBuffer, SocketFlags.None, timeout.Token);

            Encoding.UTF8.GetString(responseBuffer, 0, responseLength).ShouldContain("command executed");
            await commandExecuted.Task.WaitAsync(timeout.Token);
        }
        finally
        {
            await host.StopAsync(CancellationToken.None);
            if (File.Exists(socketPath))
            {
                File.Delete(socketPath);
            }
        }
    }

}

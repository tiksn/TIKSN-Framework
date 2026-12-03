using System;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Localization;
using NSubstitute;
using Shouldly;
using TIKSN.DependencyInjection;
using TIKSN.Localization;
using Xunit;

namespace TIKSN.Tests.Maintenance;

public sealed class MaintenanceCommandIntegrationTests
{
    [Fact]
    public async Task RegisteredCommandCanBeInvokedThroughMaintenanceSocket()
    {
        var socketPath = Path.Combine(Path.GetTempPath(), $"tiksn-shell-{Guid.NewGuid():N}.sock");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var stringLocalizer = Substitute.For<IStringLocalizer>();
        stringLocalizer[Arg.Any<string>()]
            .Returns(callInfo =>
            {
                var key = callInfo.Arg<string>();
                var value = key == LocalizationKeys.Key785393579.ToString(CultureInfo.InvariantCulture)
                    ? "exit"
                    : key;
                return new LocalizedString(key, value, resourceNotFound: false);
            });

        using var host = new HostBuilder()
            .ConfigureServices(services =>
            {
                services.AddFrameworkMaintenanceServices<TestStatusProvider>(options =>
                        options.UnixDomainSocketPath = socketPath,
                    typeof(MaintenanceShellIntegrationCommand).Assembly);
                services.AddSingleton(stringLocalizer);
            })
            .Build();

        try
        {
            await host.StartAsync(timeout.Token);

            var endpoint = new UnixDomainSocketEndPoint(socketPath);
            Socket? client = null;
            for (var attempt = 0; ; attempt++)
            {
                var candidate = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
                try
                {
                    await candidate.ConnectAsync(endpoint, timeout.Token);
                    client = candidate;
                    break;
                }
                catch (SocketException)
                {
                    candidate.Dispose();
                    if (attempt >= 20)
                    {
                        throw;
                    }

                    await Task.Delay(TimeSpan.FromMilliseconds(25), timeout.Token);
                }
            }

            using var connectedClient = client ?? throw new InvalidOperationException("Socket connection failed.");
            using var stream = new NetworkStream(connectedClient, ownsSocket: false);
            await stream.WriteAsync(Encoding.UTF8.GetBytes("integration\nAda\nexit\n"), timeout.Token);
            using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
            var response = await reader.ReadToEndAsync(timeout.Token);

            response.ShouldContain("name: ");
            response.ShouldContain("command executed: Ada");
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

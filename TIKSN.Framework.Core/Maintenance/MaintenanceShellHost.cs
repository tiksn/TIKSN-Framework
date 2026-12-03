using System.Net.Sockets;
using System.Reflection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TIKSN.Shell;

namespace TIKSN.Maintenance;

internal sealed partial class MaintenanceShellHost(
    IOptions<FrameworkMaintenanceOptions> options,
    Assembly[] commandAssemblies,
    IShellCommandEngine shellCommandEngine,
    MaintenanceSocketConsoleService consoleService,
    ILogger<MaintenanceShellHost> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        foreach (var commandAssembly in commandAssemblies)
        {
            shellCommandEngine.AddAssembly(commandAssembly);
        }

        var socketPath = options.Value.UnixDomainSocketPath;
        var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        var socketBound = false;

        try
        {
            listener.Bind(new UnixDomainSocketEndPoint(socketPath));
            socketBound = true;
            listener.Listen(backlog: 1);
            LogSocketListening(logger, socketPath);

            while (!stoppingToken.IsCancellationRequested)
            {
                Socket client;
                try
                {
                    client = await listener.AcceptAsync(stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }

                using (client)
                {
#pragma warning disable RCS1261
                    using var cancellationRegistration =
                        stoppingToken.Register(static state => ((Socket)state!).Dispose(), client);
#pragma warning restore RCS1261
                    consoleService.SetConnection(client, stoppingToken);
                    try
                    {
                        await shellCommandEngine.RunAsync().ConfigureAwait(false);
                    }
                    catch (IOException exception) when (!stoppingToken.IsCancellationRequested)
                    {
                        LogClientDisconnected(logger, exception);
                    }
                    catch (IOException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (ObjectDisposedException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    catch (SocketException exception) when (!stoppingToken.IsCancellationRequested)
                    {
                        LogClientDisconnected(logger, exception);
                    }
                    catch (SocketException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                    finally
                    {
                        consoleService.ClearConnection();
                    }
                }
            }
        }
        finally
        {
            listener.Dispose();
            if (socketBound)
            {
                File.Delete(socketPath);
            }
        }
    }

    [LoggerMessage(
        Level = LogLevel.Debug,
        Message = "Maintenance socket client disconnected.")]
    private static partial void LogClientDisconnected(ILogger logger, Exception exception);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Maintenance shell listening on socket '{SocketPath}'.")]
    private static partial void LogSocketListening(ILogger logger, string socketPath);
}

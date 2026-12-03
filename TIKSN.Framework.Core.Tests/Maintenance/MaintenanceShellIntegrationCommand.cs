using System;
using System.Threading;
using System.Threading.Tasks;
using TIKSN.Shell;

namespace TIKSN.Tests.Maintenance;

[ShellCommand("integration")]
public sealed class MaintenanceShellIntegrationCommand(IConsoleService consoleService) : IShellCommand
{
    public Task ExecuteAsync(CancellationToken cancellationToken)
    {
        var name = consoleService.ReadLine("name", ConsoleColor.Green);
        consoleService.WriteObject($"command executed: {name}");
        return Task.CompletedTask;
    }
}

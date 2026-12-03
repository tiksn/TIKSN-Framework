using Microsoft.Extensions.Options;

namespace TIKSN.Maintenance;

internal static class FrameworkMaintenanceOptionsValidator
{
    internal static bool IsValid(FrameworkMaintenanceOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return !string.IsNullOrWhiteSpace(options.UnixDomainSocketPath)
            && !options.UnixDomainSocketPath.Contains('\0', StringComparison.Ordinal);
    }

    internal static void Validate(FrameworkMaintenanceOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!IsValid(options))
        {
            throw new OptionsValidationException(
                Options.DefaultName,
                typeof(FrameworkMaintenanceOptions),
                ["The Unix domain socket path must be specified and cannot contain a null character."]);
        }
    }
}

using Microsoft.Extensions.Options;

namespace HttpConnection.Monitoring;

internal sealed class ConnectionMonitorOptionsValidator :
    IValidateOptions<ConnectionMonitorOptions>
{
    private const int MAX_INTERVAL_SECONDS = 86400;

    public ValidateOptionsResult Validate(string? name, ConnectionMonitorOptions options)
    {
        var errors = new List<string>();

        if (!IsHttpEndpoint(options.ProbeEndpoint))
        {
            errors.Add(
                "ConnectionMonitor:ProbeEndpoint must be a relative HTTP path "
                + "or an absolute HTTP or HTTPS URL without credentials or a fragment."
                );
        }

        ValidateInterval(
            options.IdleIntervalSeconds,
            nameof(options.IdleIntervalSeconds),
            errors
            );
        ValidateInterval(
            options.InitialRetryIntervalSeconds,
            nameof(options.InitialRetryIntervalSeconds),
            errors
            );
        ValidateInterval(
            options.MaxRetryIntervalSeconds,
            nameof(options.MaxRetryIntervalSeconds),
            errors
            );
        ValidateInterval(
            options.ProbeTimeoutSeconds,
            nameof(options.ProbeTimeoutSeconds),
            errors
            );

        if (options.MaxRetryIntervalSeconds < options.InitialRetryIntervalSeconds)
        {
            errors.Add(
                "ConnectionMonitor:MaxRetryIntervalSeconds must be at least "
                + "InitialRetryIntervalSeconds."
                );
        }

        if (!double.IsFinite(options.RetryMultiplier)
            || options.RetryMultiplier <= 1)
        {
            errors.Add(
                "ConnectionMonitor:RetryMultiplier must be finite and greater than one."
                );
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }

    private static bool IsHttpEndpoint(string endpoint)
    {
        if (string.IsNullOrWhiteSpace(endpoint)
            || endpoint != endpoint.Trim()
            || endpoint.Any(char.IsControl)
            || endpoint.Contains('\\')
            || endpoint.StartsWith("//", StringComparison.Ordinal)
            || endpoint.Contains('#'))
        {
            return false;
        }

        if (Uri.TryCreate(endpoint, UriKind.Absolute, out Uri? uri)
            && !endpoint.StartsWith("/", StringComparison.Ordinal))
        {
            return (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                && uri.UserInfo.Length == 0;
        }

        return Uri.TryCreate(endpoint, UriKind.Relative, out _);
    }

    private static void ValidateInterval(
        int seconds,
        string name,
        List<string> errors
        )
    {
        if (seconds is < 1 or > MAX_INTERVAL_SECONDS)
        {
            errors.Add(
                $"ConnectionMonitor:{name} must be between 1 "
                + $"and {MAX_INTERVAL_SECONDS} seconds."
                );
        }
    }
}

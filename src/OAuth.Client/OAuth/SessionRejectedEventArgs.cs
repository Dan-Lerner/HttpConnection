namespace OAuth.Client;

/// <summary>Describes a refresh grant rejected for the selected OAuth session.</summary>
public sealed class SessionRejectedEventArgs :
    EventArgs
{
    internal SessionRejectedEventArgs(
        string? identity,
        string error,
        string errorDescription
        )
    {
        Identity = identity;
        Error = error;
        ErrorDescription = errorDescription;
    }

    /// <summary>The selected user identity, or null when no user was selected.</summary>
    public string? Identity { get; }

    /// <summary>The OAuth error code returned for the refresh grant.</summary>
    public string Error { get; }

    /// <summary>The server-provided error description, or a fallback when absent.</summary>
    public string ErrorDescription { get; }
}

namespace HttpConnection;

public sealed record ConnectionStatus
{
    /// <summary>Whether the latest conclusive result established HTTP reachability.</summary>
    public bool Online { get; init; }

    /// <summary>The last completed operation, or null before any result.</summary>
    public ConnectionRequestResult? LastRequest { get; init; }

    /// <summary>When the latest HTTP response headers arrived, in UTC.</summary>
    public DateTimeOffset? LastResponseAt { get; init; }

    /// <summary>When the latest successful REST operation completed, in UTC.</summary>
    public DateTimeOffset? LastSuccessfulRequestAt { get; init; }

    /// <summary>When the current transport outage was first observed, in UTC.</summary>
    public DateTimeOffset? OfflineSince { get; init; }

    /// <summary>Count of conclusive HTTP responses used to reject stale probe failures.</summary>
    internal long ResponseVersion { get; init; }
}

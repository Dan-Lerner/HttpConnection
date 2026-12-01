using System.Net;

namespace HttpConnection;

/// <param name="Outcome">The final REST operation outcome.</param>
/// <param name="CompletedAt">When the operation completed, in UTC.</param>
/// <param name="ResponseAt">When response headers arrived, if received, in UTC.</param>
/// <param name="StatusCode">The HTTP status code, if headers were received.</param>
/// <param name="Message">Diagnostic information, if available.</param>
public sealed record ConnectionRequestResult(
    ConnectionRequestOutcome Outcome,
    DateTimeOffset CompletedAt,
    DateTimeOffset? ResponseAt,
    HttpStatusCode? StatusCode,
    string? Message
    )
{
    /// <summary>
    /// Whether this result can be used to infer HTTP server reachability.
    /// </summary>
    public bool AffectsReachability { get; init; } = true;

    /// <summary>
    /// When the HTTP operation started, in UTC.
    /// </summary>
    public DateTimeOffset StartedAt { get; init; }
}

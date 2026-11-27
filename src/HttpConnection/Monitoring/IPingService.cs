namespace HttpConnection.Monitoring;

public interface IPingService
{
    /// <summary>
    /// Sends one anonymous HTTP probe to the configured endpoint and returns its outcome.
    /// </summary>
    Task<ConnectionRequestOutcome> PingAsync(CancellationToken ct);
}

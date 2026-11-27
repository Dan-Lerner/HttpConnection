using HttpConnection.Interfaces;
using Microsoft.Extensions.Logging;

namespace HttpConnection;

public sealed class ConnectionStatusService : IConnectionStatusService
{
    private readonly object _sync = new();
    private readonly ILogger<ConnectionStatusService>? _logger;
    private ConnectionStatus _status = new();

    public ConnectionStatusService(ILogger<ConnectionStatusService>? logger = null)
    {
        _logger = logger;
    }

    public ConnectionStatus Status
    {
        get
        {
            lock (_sync)
                return _status;
        }
    }

    public bool Online
        => Status.Online;

    public event EventHandler<ConnectionStateChangedEventArgs>? ConnectionStateChanged;

    public event EventHandler<ConnectionRequestResult>? RequestCompleted;

    public void SetResult(ConnectionRequestResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        ConnectionStatus previous;
        ConnectionStatus current;

        lock (_sync)
        {
            previous = _status;
            bool online = previous.Online;
            DateTimeOffset? offlineSince = previous.OfflineSince;
            bool hasConclusiveResponse = result.AffectsReachability
                && result.Outcome != ConnectionRequestOutcome.Canceled
                && result.ResponseAt.HasValue;
            bool staleProbeFailure = result.ResponseVersionAtStart.HasValue
                && result.ResponseVersionAtStart.Value != previous.ResponseVersion;

            if (hasConclusiveResponse)
            {
                online = true;
                offlineSince = null;
            }
            else if ((result.Outcome is ConnectionRequestOutcome.Timeout
                or ConnectionRequestOutcome.TransportError)
                && result.AffectsReachability
                && !staleProbeFailure)
            {
                online = false;
                offlineSince ??= result.CompletedAt;
            }

            DateTimeOffset? lastResponseAt = previous.LastResponseAt;
            if (result.ResponseAt.HasValue
                && (!lastResponseAt.HasValue
                    || result.ResponseAt.Value > lastResponseAt.Value))
            {
                lastResponseAt = result.ResponseAt;
            }

            DateTimeOffset? lastSuccessfulRequestAt = previous.LastSuccessfulRequestAt;
            if (result.Outcome == ConnectionRequestOutcome.Success
                && (!lastSuccessfulRequestAt.HasValue
                    || result.CompletedAt > lastSuccessfulRequestAt.Value))
            {
                lastSuccessfulRequestAt = result.CompletedAt;
            }

            current = previous with
            {
                Online = online,
                LastRequest = result,
                LastResponseAt = lastResponseAt,
                LastSuccessfulRequestAt = lastSuccessfulRequestAt,
                OfflineSince = offlineSince,
                ResponseVersion = hasConclusiveResponse
                    ? previous.ResponseVersion + 1
                    : previous.ResponseVersion
            };

            _status = current;
        }

        if (previous.Online != current.Online)
        {
            Notify(
                ConnectionStateChanged,
                new ConnectionStateChangedEventArgs(previous, current)
                );
        }

        Notify(RequestCompleted, result);
    }

    private void Notify<T>(EventHandler<T>? handlers, T args)
    {
        if (handlers == null)
            return;

        foreach (EventHandler<T> handler in handlers.GetInvocationList())
        {
            try
            {
                handler(this, args);
            }
            catch (Exception exception)
            {
                _logger?.LogWarning(exception, "Connection status subscriber failed.");
            }
        }
    }
}

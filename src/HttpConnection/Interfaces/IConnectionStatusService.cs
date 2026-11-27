namespace HttpConnection.Interfaces;

public interface IConnectionStatusService
{
    /// <summary>The latest connection status snapshot.</summary>
    ConnectionStatus Status { get; }

    bool Online { get; }

    event EventHandler<ConnectionStateChangedEventArgs>? ConnectionStateChanged;

    event EventHandler<ConnectionRequestResult>? RequestCompleted;

    void SetResult(ConnectionRequestResult result);
}

namespace HttpConnection.Interfaces;

/// <summary>Receives the outcome of each HTTP operation for this connection.</summary>
public interface IConnectionObserver
{
    void OnRequestCompleted(ConnectionRequestResult result);
}

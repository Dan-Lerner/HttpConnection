namespace HttpConnection;

public sealed class ConnectionStateChangedEventArgs(
    ConnectionStatus previous,
    ConnectionStatus current
    ) : EventArgs
{
    /// <summary>The snapshot before the reachability change.</summary>
    public ConnectionStatus Previous { get; } = previous;

    /// <summary>The snapshot after the reachability change.</summary>
    public ConnectionStatus Current { get; } = current;
}

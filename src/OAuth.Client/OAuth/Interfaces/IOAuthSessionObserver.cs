namespace OAuth.Client.Interfaces;

/// <summary>Receives OAuth session rejections detected during token refresh.</summary>
public interface IOAuthSessionObserver
{
    /// <summary>Reports that the authorization server rejected a refresh grant.</summary>
    void OnSessionRejected(SessionRejectedEventArgs rejection);
}

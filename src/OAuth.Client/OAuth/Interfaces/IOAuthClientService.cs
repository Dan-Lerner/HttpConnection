using HttpConnection;

namespace OAuth.Client.Interfaces;

public interface IOAuthClientService
{
    /// <summary>Whether the authorization server is currently reachable.</summary>
    bool Online { get; }

    /// <summary>Raised when HTTP reachability of the authorization server changes.</summary>
    event EventHandler<ConnectionStateChangedEventArgs>? ConnectionStateChanged;

    bool HasValidAccessToken();

    bool HasRefreshToken();

    void RevokeAccessToken(string accessToken);

    Task<string?> GetAccessTokenAsync(CancellationToken ct);

    Task SetUserAsync(
        string identity,
        CancellationToken ct
        );

    Task<OAuthLoginResult> LoginInteractiveAsync(
        string? userName,
        bool forceReauthentication,
        CancellationToken ct
        );

    Task RevokeAccessAsync(CancellationToken ct);

    Task LogoutAsync(CancellationToken ct);
}

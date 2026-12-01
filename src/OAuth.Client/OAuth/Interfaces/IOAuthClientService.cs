namespace OAuth.Client.Interfaces;

public interface IOAuthClientService
{

    bool HasValidAccessToken();

    /// <summary>Whether the selected user has a stored refresh token, without validating it.</summary>
    bool HasRefreshToken();

    void RevokeAccessToken(string accessToken);

    /// <summary>
    /// Returns a usable access token, refreshing the session when necessary.
    /// Returns null when the session is locked or no refresh token is available.
    /// </summary>
    /// <exception cref="OAuthProtocolException">
    /// The authorization server returned an OAuth error. For invalid_grant, the
    /// stored session is cleared before the exception propagates, unless cleanup fails.
    /// </exception>
    Task<string?> GetAccessTokenAsync(CancellationToken ct);

    /// <summary>
    /// Selects the user and loads its stored refresh token locally, without a network request.
    /// Clears the prior access token.
    /// </summary>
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

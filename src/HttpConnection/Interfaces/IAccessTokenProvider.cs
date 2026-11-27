namespace HttpConnection.Interfaces;

/// <summary>Supplies access tokens for HTTP requests.</summary>
public interface IAccessTokenProvider
{
    /// <summary>
    /// Returns a usable token, or null when the request should be sent without
    /// bearer authentication. Acquisition failures propagate to the caller.
    /// </summary>
    Task<string?> GetAccessTokenAsync(CancellationToken ct);

    /// <summary>
    /// Invalidates the specified rejected token without revoking a different,
    /// newer token. This operation does not retry the HTTP request.
    /// </summary>
    void RevokeAccessToken(string accessToken);
}

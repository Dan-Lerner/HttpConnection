using OAuth.Client;

// SecureStorage derives its storage identity from this type's full name.
namespace HttpConnection.OAuth;

internal class OAuthPersistedSession
{
    public OAuthPersistedSession()
    { }

    public OAuthPersistedSession(
        TokenSession session
        )
    {
        RefreshToken = session.RefreshToken;
    }

    public string? RefreshToken { get; init; }

    public DateTimeOffset CreatedAt { get; init; }

    public DateTimeOffset? RefreshTokenExpiresAt { get; init; }
}

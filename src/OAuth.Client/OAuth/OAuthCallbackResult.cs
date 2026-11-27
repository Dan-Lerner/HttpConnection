namespace OAuth.Client;

public sealed record OAuthCallbackResult(
    string? Code,
    string? State,
    string? Error,
    string? ErrorDescription
    );

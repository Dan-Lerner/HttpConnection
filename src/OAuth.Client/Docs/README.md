# OAuth.Client

This project contains the OAuth/OIDC client previously located in HttpConnection. Use `OAuth.Client` and `OAuth.Client.Interfaces` in source code. The internal persisted-session type retains its legacy storage identity. It uses a separate anonymous `HttpRestApiClient` for discovery, token exchange, refresh, and revocation. The OAuth session implements `IAccessTokenProvider` for authorized resource requests.

## Authorization server connectivity

AddOAuthClient registers the OAuth HTTP client and session services. The
application supplies connection status tracking and schedules anonymous probes
when it needs them. IOAuthClientService reports protocol and session failures;
optional IOAuthSessionObserver receives invalid_grant notifications.

# OAuth.Client

This project contains the OAuth/OIDC client previously located in HttpConnection. Use `OAuth.Client` and `OAuth.Client.Interfaces` in source code. The internal persisted-session type retains its legacy storage identity. It uses a separate anonymous `HttpRestApiClient` for discovery, token exchange, refresh, and revocation. The OAuth session implements `IAccessTokenProvider` for authorized resource requests.

## Authorization server connectivity

The application host starts the OAuth ping service for the OAuthService
connection. It sends anonymous probes to the OIDC discovery endpoint derived
from Authority. Configure intervals and the probe timeout in the
ConnectionMonitor subsection of the OAuth settings.

IOAuthClientService exposes Online and ConnectionStateChanged for that same
connection. An HTTP response establishes reachability, including an HTTP error.
Applications can use the reported status to decide when to start OAuth operations.

# OAuth.Client

OAuth/OIDC client session, browser login, token storage, validation, and Bearer token provider for .NET 9 applications.

The package depends on HttpConnection for anonymous HTTP requests to the authorization server. Resource clients obtain Bearer tokens through the narrow `IAccessTokenProvider` contract in HttpConnection. Register OAuth with `AddOAuthClient` and keep authorization-server requests on the anonymous keyed connection.

## Token acquisition failures

`GetAccessTokenAsync` propagates `OAuthProtocolException`, including `invalid_grant`.
Inspect `Error`, `ErrorDescription`, or `IsInvalidGrant` to classify the server response.
An invalid grant clears the stored session before propagation; a cleanup failure
propagates instead if the session cannot be cleared. A later call without a stored
refresh token returns null, as does a call while the session is locked.

When called through HttpConnection's bearer handler, the protocol exception is
preserved in `AccessTokenAcquisitionException.InnerException`, and the resource
request is not sent. Direct OAuth service calls retain the original exception type.

Applications may register IOAuthSessionObserver to receive invalid_grant from
refresh attempts, including calls made by the bearer handler. The notification
contains the selected identity and OAuth error data. It runs after the token lock
is released, even if clearing the rejected session fails. Observer failures are
logged and do not replace the refresh or storage failure. Consumers should check
the current user before acting.

AddOAuthClient registers the anonymous OAuth HTTP client and the OAuth services.
The application owns connection status tracking and any background probes.

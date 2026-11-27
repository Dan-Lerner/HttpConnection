# OAuth.Client

OAuth/OIDC client session, browser login, token storage, validation, and Bearer token provider for .NET 9 applications.

The package depends on HttpConnection for anonymous HTTP requests to the authorization server. Resource clients obtain Bearer tokens through the narrow `IAccessTokenProvider` contract in HttpConnection. Register OAuth with `AddOAuthClient` and keep authorization-server requests on the anonymous keyed connection.

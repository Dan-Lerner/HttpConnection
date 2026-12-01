# HttpConnection

HTTP clients with proxy configuration and optional bearer access tokens.

Package version: 0.1.0; target framework: net9.0.

Connection monitoring and status events are application-owned; consumers of the previous monitoring API require migration.
It contains no application-specific configuration, credentials or user data.

A platform-neutral TFM allows .NET 9/10 consumers. DPAPI storage and its DI registration
remain Windows-only APIs; this release preserves namespaces and persisted data formats.

## Connection results

Register a keyed `IConnectionObserver` for each connection to receive
`ConnectionRequestResult` through `OnRequestCompleted`. The HTTP client does not maintain
online state or start a background monitor. The application owns those policies.
`StartedAt` records when each operation began in UTC; consumers can compare it
with the latest response time to ignore a probe failure overtaken by a response.
Clock timestamps do not establish exact ordering for simultaneous operations.
Token-acquisition failures do not affect the resource server's reachability.

## Request deadlines

The REST client applies HttpClient.Timeout to the complete operation, including
token acquisition and response-body reading. An explicit anonymous request
timeout can shorten this deadline. Caller cancellation propagates as
OperationCanceledException, while a request timeout is reported as
TimeoutException. Bearer token acquisition failures are wrapped in
AccessTokenAcquisitionException with the original exception in InnerException.
Token acquisition timeouts are also wrapped and expose IsTimeout = true; caller
cancellation remains unwrapped. A failure during bearer token acquisition leaves
the resource server's reachability unchanged.

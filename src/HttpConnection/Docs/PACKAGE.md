# HttpConnection

HTTP clients with proxy configuration and optional bearer access tokens.

Package version: 0.1.0; target framework: net9.0.

This package preserves the original public namespaces and runtime behavior from Templates.
It contains no application-specific configuration, credentials or user data.

A platform-neutral TFM allows .NET 9/10 consumers. DPAPI storage and its DI registration
remain Windows-only APIs; this release preserves namespaces and persisted data formats.

## Connection monitoring

Register the optional monitor with AddConnectionMonitor to probe a configured
endpoint anonymously. An HTTP response, including an error status, establishes
reachability. The status is available to applications for their own request
policies. REST requests can run at any connection status.

## Request deadlines

The REST client applies HttpClient.Timeout to the complete operation, including
token acquisition and response-body reading. An explicit anonymous request
timeout can shorten this deadline. Caller cancellation propagates as
OperationCanceledException, while a request timeout is reported as
TimeoutException. A failure during bearer token acquisition leaves the resource
server's reachability unchanged.

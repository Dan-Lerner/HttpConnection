# HttpConnection

Reusable HTTP clients with proxy configuration and optional bearer access tokens.
The application registers a keyed `IConnectionObserver` when it wants to
receive request results. `HttpConnection` reports each outcome through `OnRequestCompleted`;
the application owns connection state, monitoring, scheduling, and events.

`ConnectionClientFactory.Create(Uri, TimeSpan, ...)` creates a caller-owned client
with a base server URL. `Create(TimeSpan, ...)` leaves BaseAddress unset for callers
that send absolute URLs to several servers. Both accept optional `ProxySettings`.
A null configuration preserves native .NET proxy behavior; an explicit
configuration selects disabled, system, or manually configured proxy mode.

HTTP redirects and cookies are disabled. Default TLS certificate validation is
retained. Dispose caller-owned clients; clients created by a DI singleton factory
are disposed by the container.

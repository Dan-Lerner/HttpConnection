# Application-owned connection monitoring

This source change separates HTTP/OAuth operations from application monitoring.
Package versions are unchanged. No packages are published by this change, and
WpfClient migration is a separate step.

## HTTP contract

`IConnectionObserver` replaces `IConnectionStatusService` and exposes only
`OnRequestCompleted(ConnectionRequestResult result)`. Register an application-owned keyed
singleton using the same key as its HttpRestApiClient. The receiver is optional;
without it requests still execute and no result notifications are collected.

The library no longer owns ConnectionStatusService, ConnectionStatus,
ConnectionStateChangedEventArgs, PingService, IPingService, monitor options,
scheduling, or hosted-service registration. Their previous sources are backed up
under `Docs/Backups/ConnectionBoundary-20261130173257` for the application migration.

Results retain outcome, completion/header times, HTTP status and diagnostics.
`StartedAt` replaces the private response-version coupling. The application can
compare it to a newer conclusive response when ignoring stale probe failures.
These UTC timestamps are not a strict ordering guarantee under clock changes or
equal timestamps. `AffectsReachability` must be honored: token acquisition failure
must not mark the resource server offline. Cancellation is not a transport outage.
The receiver must be thread-safe, quick, and avoid running UI/network work inline.

## OAuth contract

`IOAuthClientService` no longer exposes Online, ConnectionStateChanged, or
SessionRejected. Register an optional singleton `IOAuthSessionObserver` to receive
`OnSessionRejected(SessionRejectedEventArgs)` for a rejected refresh grant.
The identity and OAuth error data are captured before clearing the session.
The observer runs after the token semaphore is released, even if cleanup fails.
The original OAuth exception (or cleanup failure) still propagates to the caller;
the bearer handler continues to wrap token acquisition failures.

No session-generation protection is introduced. Notifications can arrive after a
user switch; handling that race remains deferred. Observer implementations must
not depend on IOAuthClientService/AuthCoordinator during construction in a way
that creates a DI cycle. Prefer an application-owned notification relay.

## Next application step

- Provide one state/result receiver per connection, including OAuthService.
- Move the monitor and its lifecycle registration into the application.
- Subscribe coordinators to application connection events rather than OAuth events.
- Route IOAuthSessionObserver notifications through the application's Dispatcher.
- Replace references to removed library monitoring/status types before adopting
  newly packed binaries. Existing WpfClient package references/cache are untouched.

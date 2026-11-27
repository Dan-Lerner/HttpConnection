# OAuth extraction: option 3

Implemented on 2026-11-25 in the independent HttpConnection library and WpfClient.

## Boundaries

- HttpConnection 0.2.0 owns HTTP transport, proxy/settings integration, REST
  operations, public HTTP response exceptions and IAccessTokenProvider.
- Its bearer handler requests an access token and invalidates the specific
  token rejected by a resource server. It does not know IOAuthClientService,
  refresh tokens, browser login, OIDC, PIN or secure storage.
- OAuth.Client 0.1.0 owns OAuth/OIDC, PKCE, callbacks, validation, sessions and
  persistence. It depends on HttpConnection, OAuth.Contracts and SecureStorage.
- Existing HttpConnection.OAuth namespaces and storage type names are preserved.
- The new project is included in HttpConnection.sln. WpfClient continues to
  consume packages, not source project references outside its repository.

## Dependency injection

AddOAuthClient registers one IOAuthClientService singleton. IAccessTokenProvider
resolves that same instance. The AuthServer connection is registered with
AddAnonymousHttpRestApiClient and has no token provider or bearer handler.
Resource connections resolve IAccessTokenProvider through their existing HTTP
registration. This preserves the acyclic object graph as well as one-way project
references. The narrow interface alone is not a remedy for an incorrectly wired
OAuth connection.

## Package delivery

The new package identities are HttpConnection 0.2.0 and OAuth.Client 0.1.0.
HttpConnection's public factory now accepts IAccessTokenProvider, which makes the
version change intentional. Existing no-authentication factory overloads remain
available. OAuth.Contracts 0.1.0 and SecureStorage 0.1.1 are unchanged.

Run the workspace build/Pack-HttpConnection.ps1 when build/pack is authorized.
It packs HttpConnection followed by OAuth.Client and refuses to overwrite an
existing package. Existing dependency packages must already be available in the
configured feed. Then restore/build WpfClient normally. OAuth.Client is mapped
to DotnetLocal in both workspace and WpfClient NuGet.Config.

No build, pack, tests or application launch were performed for this extraction.
Package references are prepared in source; the new packages have not been
published. Static checks do not establish compilation or runtime correctness.

## Preserved behavior and limits

The extraction preserves refresh serialization, token rotation, PIN gating,
401 invalidation without request retry, OAuth error classification, configured
proxy for discovery/JWKS and settings refresh notifications. It does not implement
ping, offline retry, session-generation guards or client replacement race fixes.

## Rollback

A byte-for-byte snapshot with verified SHA-256 hashes is stored in
Docs/Backups/2026-11-25-oauth-extraction. It covers changed source, project files,
package configuration, documentation and the packaging script. It does not
contain user tokens, proxy credentials, build outputs or package caches.

After extraction the backup includes changes.json, listing each affected path
and its before/after hash. Run the following from the HttpConnection repository:

```powershell
.\Docs\Restore-OAuthExtraction.ps1
```

The script first verifies all backup files and current hashes. If a tracked file
has been edited since extraction, it stops before any mutation; reconcile that
file manually rather than overwriting later work. It restores only affected
original files and removes only explicitly listed newly added files. Unknown
files are left alone. The backup and rollback tools remain available afterwards.

Rollback has not been executed against the working tree. It does not remove
published packages or NuGet caches; no packages were produced in this task.

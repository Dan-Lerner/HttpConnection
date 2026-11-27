# Package dependencies

HttpConnection 0.2.0 contains HTTP transport, REST operations, proxy settings and
a bearer handler depending only on IAccessTokenProvider. It no longer references
OAuth.Client, OAuth.Contracts, SecureStorage or IdentityModel.

OAuth.Client 0.1.0 references HttpConnection 0.2.0, OAuth.Contracts 0.1.0 and
SecureStorage 0.1.1. Existing OAuth namespaces and persisted data formats remain
unchanged. XmlTypedSettings remains a versioned dependency from the workspace feed.

Package order: existing XmlTypedSettings, OAuth.Contracts and SecureStorage;
then HttpConnection 0.2.0 and OAuth.Client 0.1.0. The workspace script
build/Pack-HttpConnection.ps1 publishes the latter two without overwriting
existing package versions. Packing project references produces package
dependencies, not embedded project DLLs.

There are no references to Templates source projects. Third-party packages still
require nuget.org or an existing package cache. XmlTypedSettings retains its
Microsoft.AspNetCore.App framework reference; this extraction does not change it.

## .NET 10 tool compatibility

HttpConnection and OAuth.Client target net9.0. DPAPI, its factory and
AddSecureStorage remain Windows-only. Existing packages remain in the feed;
consumers pinned to HttpConnection 0.1.1 are unaffected. WpfClient explicitly
references both new packages. They must be published before its next restore.

The AuthServer connection is anonymous and never resolves IAccessTokenProvider.
Resource clients obtain the same OAuthClientService singleton through that
interface; no second token store is created. See OAUTH-EXTRACTION.md for details
and rollback instructions.

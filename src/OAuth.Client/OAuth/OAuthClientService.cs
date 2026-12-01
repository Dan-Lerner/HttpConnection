using OAuth.Client.Helpers;
using HttpConnection.Interfaces;
using OAuth.Client.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using OAuth.Contracts.Dto;
using System.Security.Claims;

namespace OAuth.Client;

internal sealed class OAuthClientService :
    IOAuthClientService,
    IAccessTokenProvider
{
    #region Fields

    private readonly OAuthApiProvider _oauthProvider;
    private readonly ITokenStore _tokenStore;
    private readonly IOidcTokenValidator _tokenValidator;
    private readonly OAuthOptions _options;
    private readonly IOuterLockStatus? _outerLockStatus;
    private readonly TimeProvider _timeProvider;
    private readonly IOAuthSessionObserver? _sessionObserver;
    private readonly ILogger<OAuthClientService> _logger;
    private string? _selectedIdentity;

    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    #endregion

    #region Constructors

    public OAuthClientService(
        OAuthApiProvider oauthProvider,
        ITokenStore tokenStore,
        IOidcTokenValidator tokenValidator,
        IOptions<OAuthOptions> options,
        IOuterLockStatus? outerLockStatus,
        TimeProvider timeProvider,
        IOAuthSessionObserver? sessionObserver,
        ILogger<OAuthClientService> logger
        )
    {
        ArgumentNullException.ThrowIfNull(oauthProvider);
        ArgumentNullException.ThrowIfNull(tokenStore);
        ArgumentNullException.ThrowIfNull(tokenValidator);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _oauthProvider = oauthProvider;
        _tokenStore = tokenStore;
        _tokenValidator = tokenValidator;
        _options = options.Value;
        _outerLockStatus = outerLockStatus;
        _timeProvider = timeProvider;
        _sessionObserver = sessionObserver;
        _logger = logger;
    }

    #endregion

    #region Properties


    private bool IsLockedOutside
        => _outerLockStatus?.Locked ?? false;

    #endregion

    #region Public methods

    public bool HasValidAccessToken()
        => _tokenStore.IsAccessTokenValid();

    public bool HasRefreshToken()
        => _tokenStore.HasRefreshToken();

    public void RevokeAccessToken(string accessToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accessToken);

        _tokenStore.RevokeAccessToken(accessToken);
    }

    public async Task SetUserAsync(
        string identity,
        CancellationToken ct
        )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identity);

        await _tokenLock
            .WaitAsync(ct)
            .ConfigureAwait(false);

        try
        {
            _selectedIdentity = null;

            await _tokenStore
                .SetUserAsync(identity, ct)
                .ConfigureAwait(false);

            _selectedIdentity = identity;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    public async Task<string?> GetAccessTokenAsync(CancellationToken ct)
    {
        if (IsLockedOutside)
            return null;

        await _tokenLock
            .WaitAsync(ct)
            .ConfigureAwait(false);

        SessionRejectedEventArgs? rejected = null;

        try
        {
            if (IsLockedOutside)
                return null;

            if (_tokenStore.IsAccessTokenValid())
            {
                string? currentAccessToken = _tokenStore.GetAccessToken();

                if (!string.IsNullOrWhiteSpace(currentAccessToken))
                    return IsLockedOutside ? null : currentAccessToken;
            }

            string? refreshToken = _tokenStore.GetRefreshToken();

            if (string.IsNullOrWhiteSpace(refreshToken))
                return null;

            TokenSession session;

            try
            {
                session = await RefreshSessionAsync(refreshToken, ct)
                    .ConfigureAwait(false);
            }
            catch (OAuthProtocolException exception)
            when (exception.IsInvalidGrant)
            {
                rejected = new SessionRejectedEventArgs(
                    _selectedIdentity,
                    exception.Error,
                    exception.ErrorDescription
                    );

                await _tokenStore
                    .ClearAsync(ct)
                    .ConfigureAwait(false);

                throw;
            }

            TokenSession sessionToStore = IsLockedOutside
                ? session.WithoutAccessToken()
                : session;

            await _tokenStore
                .SetSessionAsync(sessionToStore, ct)
                .ConfigureAwait(false);

            if (IsLockedOutside)
            {
                _tokenStore.RevokeAccessToken(session.AccessToken);

                return null;
            }

            return session.AccessToken;
        }
        finally
        {
            _tokenLock.Release();

            if (rejected != null)
                OnSessionRejected(rejected);
        }
    }

    public async Task<OAuthLoginResult> LoginInteractiveAsync(
        string? user,
        bool forceReauthentication,
        CancellationToken ct
        )
    {
        OAuthMapDto serverMap = await _oauthProvider
            .GetOAuthMapAsync(ct)
            .ConfigureAwait(false);

        ct.ThrowIfCancellationRequested();

        PkceSession authorization = PkceSession.Create();

        using var callbackListener = new OAuthCallbackListener(
            _options.RedirectUri
            );

        callbackListener.Start();

        string authorizationUri = CreateAuthorizationUri(
            serverMap,
            authorization,
            user,
            forceReauthentication
            );

        SystemOperations.OpenInBrowser(authorizationUri);

        OAuthCallbackResult callback = await callbackListener
            .WaitAsync(
                TimeSpan.FromSeconds(_options.CallbackTimeoutSeconds),
                ct
                )
            .ConfigureAwait(false);

        PkceValidator.ValidateAuthorizationCallback(
            callback,
            authorization
            );

        TokenResponseDto tokens = await _oauthProvider
            .ExchangeCodeForTokensAsync(
                callback.Code!,
                authorization.CodeVerifier,
                ct
                )
            .ConfigureAwait(false);

        OpenIdConnectConfiguration configuration = await _oauthProvider
            .GetOidcConfigurationAsync(ct)
            .ConfigureAwait(false);

        ClaimsPrincipal? validatedPrincipal = await _tokenValidator
            .ValidateAsync(
                tokens,
                configuration,
                authorization.Nonce,
                ct
                )
            .ConfigureAwait(false);

        ClaimsPrincipal principal = validatedPrincipal
            ?? throw OAuthExceptionFactory.CreateResponseValidationException(
                OAuthResponseKind.IdToken,
                "ID token validation failed."
                );

        OAuthLoginResult loginResult = OAuthLoginResultFactory.Create(
            principal,
            user
            );

        TokenSession session = TokenSessionBuilder.Create(
            tokens,
            null,
            _timeProvider.GetUtcNow()
            );

        await _tokenLock
            .WaitAsync(ct)
            .ConfigureAwait(false);

        try
        {
            _selectedIdentity = null;

            await _tokenStore
                .SetUserAsync(loginResult.Identity, ct)
                .ConfigureAwait(false);

            await _tokenStore
                .SetSessionAsync(session, ct)
                .ConfigureAwait(false);

            _selectedIdentity = loginResult.Identity;
        }
        finally
        {
            _tokenLock.Release();
        }

        return loginResult;
    }

    public async Task RevokeAccessAsync(CancellationToken ct)
    {
        await _tokenLock
            .WaitAsync(ct)
            .ConfigureAwait(false);

        try
        {
            string? accessToken = _tokenStore.GetAccessToken();

            _tokenStore.RevokeAccessToken(accessToken);
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    public async Task LogoutAsync(CancellationToken ct)
    {
        string? refreshToken;

        await _tokenLock
            .WaitAsync(ct)
            .ConfigureAwait(false);

        try
        {
            refreshToken = _tokenStore.GetRefreshToken();
            _selectedIdentity = null;

            await _tokenStore
                .ClearAsync(ct)
                .ConfigureAwait(false);
        }
        finally
        {
            _tokenLock.Release();
        }

        if (string.IsNullOrWhiteSpace(refreshToken))
            return;

        await _oauthProvider
            .RevokeRefreshTokenAsync(refreshToken, ct)
            .ConfigureAwait(false);
    }

    #endregion

    #region Private methods


    private string CreateAuthorizationUri(
        OAuthMapDto serverMap,
        PkceSession session,
        string? user,
        bool forceReauthentication
        )
    {
        var redirectUri = new Uri(_options.RedirectUri);

        var parameters = new Dictionary<string, string>
        {
            ["client_id"] = _options.ClientId,
            ["redirect_uri"] = redirectUri.AbsoluteUri,
            ["response_type"] = "code",
            ["scope"] = _options.Scopes,
            ["code_challenge"] = session.CodeChallenge,
            ["code_challenge_method"] = "S256",
            ["state"] = session.State,
            ["nonce"] = session.Nonce
        };

        if (!string.IsNullOrWhiteSpace(user))
            parameters["login_hint"] = user;

        if (forceReauthentication)
            parameters["prompt"] = "login";

        return UriOperations.BuildUri(
            serverMap.AuthorizationEndpoint,
            parameters);
    }

    private void OnSessionRejected(SessionRejectedEventArgs args)
    {
        if (_sessionObserver == null)
            return;

        try
        {
            _sessionObserver.OnSessionRejected(args);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "The OAuth session observer failed.");
        }
    }

    private async Task<TokenSession> RefreshSessionAsync(
        string previousRefreshToken,
        CancellationToken ct
        )
    {
        TokenResponseDto response = await _oauthProvider
            .RefreshAsync(previousRefreshToken, ct)
            .ConfigureAwait(false);

        return TokenSessionBuilder.Create(
            response,
            previousRefreshToken,
            _timeProvider.GetUtcNow()
            );
    }

    #endregion
}

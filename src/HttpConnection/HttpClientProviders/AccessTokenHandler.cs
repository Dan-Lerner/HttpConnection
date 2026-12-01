using HttpConnection.Interfaces;
using System.Net;
using System.Net.Http.Headers;

namespace HttpConnection.HttpClientProviders;

internal sealed class AccessTokenHandler :
    DelegatingHandler
{
    private readonly IAccessTokenProvider _tokenProvider;

    internal AccessTokenHandler(IAccessTokenProvider tokenProvider)
    {
        _tokenProvider = tokenProvider;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
        )
    {
        if (AnonymousRequestOptions.IsAnonymous(request))
        {
            request.Headers.Authorization = null;

            return await base.SendAsync(request, cancellationToken)
                .ConfigureAwait(false);
        }

        string? token;

        try
        {
            token = await _tokenProvider
                .GetAccessTokenAsync(cancellationToken)
                .ConfigureAwait(false);

            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (Exception exception)
        {
            if (request.Options.TryGetValue(HttpRequestExecution.Key, out var execution))
                execution.TokenAcquisitionFailed = true;

            if (exception is OperationCanceledException
                && cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            throw new AccessTokenAcquisitionException(exception);
        }

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                token
                );
        }

        HttpResponseMessage response = await base
            .SendAsync(request, cancellationToken)
            .ConfigureAwait(false);

        if (!string.IsNullOrWhiteSpace(token) &&
            response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _tokenProvider.RevokeAccessToken(token);
        }

        return response;
    }
}

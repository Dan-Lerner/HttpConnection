using HttpConnection.Interfaces;
using HttpConnection.Settings;
using System.Net.Http;

namespace HttpConnection.HttpClientProviders.Interfaces;

internal interface IHttpClientBuilder
{
    HttpClient Create(
        ServerSettings? serverSettings,
        ProxySettings? proxySettings,
        IAccessTokenProvider? tokenProvider
        );
}

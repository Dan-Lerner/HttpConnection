using HttpConnection.HttpClientProviders.Interfaces;
using HttpConnection.Interfaces;
using HttpConnection.Settings;
using XmlTypedSettings;

namespace HttpConnection.HttpClientProviders;

internal sealed class HttpClientProvider
    : IHttpClientProvider
{
    #region Fields

    private readonly IHttpClientBuilder _clientBuilder;
    private readonly ISettings<ServerSettings>? _serverSettings;
    private readonly ISettings<ProxySettings>? _proxySettings;
    private readonly IAccessTokenProvider? _tokenProvider;

    HttpClient _client;

    #endregion

    #region Constructors

    public HttpClientProvider(
        IHttpClientBuilder clientBuilder,
        ISettings<ServerSettings>? serverSettings,
        ISettings<ProxySettings>? proxySettings,
        IAccessTokenProvider? tokenProvider
        )
    {
        _clientBuilder = clientBuilder;
        _serverSettings = serverSettings;
        _proxySettings = proxySettings;
        _tokenProvider = tokenProvider;

        _client = _clientBuilder.Create(
            _serverSettings?.Value,
            _proxySettings?.Value,
            _tokenProvider
            );
    }

    #endregion

    #region Properties

    public ServerSettings? ServerSettings
        => _serverSettings?.Value;

    public ProxySettings? ProxySettings
        => _proxySettings?.Value;

    #endregion

    #region Methods

    #endregion

    #region IHttpClientProvider Implementation 

    public HttpClient Client
        => Volatile.Read(ref _client);

    public void OnSettingsUpdated()
        => ReplaceClient();

    #endregion

    #region Private methods

    private void ReplaceClient()
    {
        var newClient = _clientBuilder.Create(
            _serverSettings?.Value,
            _proxySettings?.Value,
            _tokenProvider
            );

        HttpClient oldClient = Interlocked.Exchange(ref _client, newClient);

        // !!! Potential problem
        oldClient.Dispose();
    }

    #endregion
}

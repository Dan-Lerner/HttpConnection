using HttpConnection;
using HttpConnection.Interfaces;
using HttpConnection.Monitoring;
using OAuth.Client.Interfaces;
using ExampleWPFClient.Infrastructure.SecureStore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace OAuth.Client;

public static class OAuthServiceCollectionExtensions
{
    public const string ServiceKey = "OAuthService";

    public static IServiceCollection AddOAuthClient(
        this IServiceCollection services,
        IConfigurationSection optionsSection,
        string? proxySettingsSectionName
        )
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(optionsSection);

        services.AddOptions<OAuthOptions>()
            .Bind(optionsSection)
            .Validate(
                static options =>
                    Uri.TryCreate(options.Authority, UriKind.Absolute, out _) &&
                    Uri.TryCreate(options.RedirectUri, UriKind.Absolute, out _) &&
                    !string.IsNullOrWhiteSpace(options.ClientId) &&
                    !string.IsNullOrWhiteSpace(options.Scopes) &&
                    options.AccessTokenSafetyWindowSeconds is >= 0 and <= 300,
                "OAuth configuration is invalid."
                )
            .ValidateOnStart();

        services.TryAddSingleton<TimeProvider>(TimeProvider.System);

        services.AddSingleton<ITokenStore, TokenStore>(
            (serviceProvider) =>
            {
                var storageFactory = serviceProvider
                    .GetRequiredService<ISecureStorageFactory>();

                var options = serviceProvider
                    .GetRequiredService<IOptions<OAuthOptions>>();

                var timeProvider = serviceProvider
                    .GetRequiredService<TimeProvider>();

                return new TokenStore(
                    storageFactory,
                    options,
                    timeProvider
                    );
            });

        var jsonOptions = new JsonSerializerOptions()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
        };

        services.AddHttpRestApiClient(
            ServiceKey,
            proxySettingsSectionName,
            jsonOptions
            );

        services.AddConnectionMonitor(
            ServiceKey,
            optionsSection.GetSection(ConnectionMonitorOptions.SECTION_NAME)
            );

        services.AddOptions<ConnectionMonitorOptions>(ServiceKey)
            .PostConfigure<IOptions<OAuthOptions>>((monitorOptions, oauthOptions) =>
            {
                monitorOptions.ProbeEndpoint = oauthOptions.Value.DiscoveryEndpoint;
            });

        services.AddSingleton<OAuthApiProvider>(
            static (serviceProvider) =>
            {
                var httpClient = serviceProvider
                    .GetRequiredKeyedService<HttpRestApiClient>(ServiceKey);

                var options = serviceProvider
                    .GetRequiredService<IOptions<OAuthOptions>>();

                return new OAuthApiProvider(
                    httpClient,
                    options
                    );
            });

        services.AddSingleton<IOidcTokenValidator, OidcTokenValidator>();

        services.AddSingleton<IOAuthClientService, OAuthClientService>(
            (serviceProvider) =>
            {
                var apiProvider = serviceProvider
                    .GetRequiredService<OAuthApiProvider>();

                var tokenStore = serviceProvider
                    .GetRequiredService<ITokenStore>();

                var tokenValidator = serviceProvider
                    .GetRequiredService<IOidcTokenValidator>();

                var options = serviceProvider
                    .GetRequiredService<IOptions<OAuthOptions>>();

                var localAuthorizationService = serviceProvider
                    .GetService<IOuterLockStatus>();

                var timeProvider = serviceProvider
                    .GetRequiredService<TimeProvider>();

                var connectionStatus = serviceProvider
                    .GetRequiredKeyedService<IConnectionStatusService>(ServiceKey);

                return new OAuthClientService(
                    apiProvider,
                    tokenStore,
                    tokenValidator,
                    options,
                    localAuthorizationService,
                    timeProvider,
                    connectionStatus
                    );
            });

        services.AddSingleton<IAccessTokenProvider>(
            serviceProvider => (IAccessTokenProvider)serviceProvider
                .GetRequiredService<IOAuthClientService>()
            );

        return services;
    }
}

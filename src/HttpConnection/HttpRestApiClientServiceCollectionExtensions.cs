using HttpConnection.HttpClientProviders;
using HttpConnection.Interfaces;
using HttpConnection.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using XmlTypedSettings;

namespace HttpConnection;

public static class HttpRestApiClientServiceCollectionExtensions
{
    public static IServiceCollection AddHttpRestApiClient(
        this IServiceCollection services,
        string connectionName,
        string? proxySettingsSectionName,
        JsonSerializerOptions? jsonOptions
        )
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionName);

        services.TryAddSingleton<HttpClientBuilder>();

        services.TryAddKeyedSingleton<IConnectionStatusService, ConnectionStatusService>(
            connectionName
            );

        services.AddKeyedSingleton<IHttpClientProvider, HttpClientProvider>(
            connectionName,
            (serviceProvider, serviceKey) =>
            {
                var clientBuilder = serviceProvider
                    .GetRequiredService<HttpClientBuilder>();

                ISettings<ProxySettings>? proxySettings = proxySettingsSectionName == null
                    ? null
                    : serviceProvider.GetRequiredKeyedService<ISettings<ProxySettings>>(
                        proxySettingsSectionName
                        );

                return new HttpClientProvider(
                    clientBuilder,
                    null,
                    proxySettings,
                    null
                    );
            });

        services.AddKeyedSingleton<HttpRestApiClient>(
            connectionName,
            (serviceProvider, serviceKey) =>
            {
                IHttpClientProvider clientProvider = serviceProvider
                    .GetRequiredKeyedService<IHttpClientProvider>(connectionName);

                var statusService = serviceProvider
                    .GetRequiredKeyedService<IConnectionStatusService>(connectionName);

                ILogger<HttpRestApiClient> logger = serviceProvider
                    .GetRequiredService<ILogger<HttpRestApiClient>>();

                return new HttpRestApiClient(
                    clientProvider,
                    statusService,
                    logger,
                    jsonOptions
                    );
            });

        return services;
    }

    public static IServiceCollection AddHttpRestApiBearerClient(
        this IServiceCollection services,
        string connectionName,
        ServerSettings defaultServerSettings,
        string proxySettingsSectionName
        )
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionName);

        services.AddSettings<ServerSettings>(
            connectionName,
            () => defaultServerSettings
            );

        services.AddSettingsValidator<ServerSettings, ServerSettingsValidator>(
            connectionName);

        services.TryAddSingleton<HttpClientBuilder>();

        services.TryAddKeyedSingleton<IConnectionStatusService, ConnectionStatusService>(
            connectionName
            );

        services.AddKeyedSingleton<IHttpClientProvider, HttpClientProvider>(
            connectionName,
            (serviceProvider, serviceKey) =>
            {
                string connectionName = GetConnectionName(serviceKey);

                var clientBuilder = serviceProvider
                    .GetRequiredService<HttpClientBuilder>();

                var serverSettings = serviceProvider
                    .GetRequiredKeyedService<ISettings<ServerSettings>>(
                        connectionName
                        );

                var proxySettings = serviceProvider
                    .GetRequiredKeyedService<ISettings<ProxySettings>>(
                        proxySettingsSectionName
                        );

                var tokenProvider = serviceProvider
                    .GetService<IAccessTokenProvider>();

                return new HttpClientProvider(
                    clientBuilder,
                    serverSettings,
                    proxySettings,
                    tokenProvider
                    );
            });

        services.AddKeyedSingleton<HttpRestApiClient>(
            connectionName,
            (serviceProvider, serviceKey) =>
            {
                string connectionName = GetConnectionName(serviceKey);

                IHttpClientProvider httpClientProvider = serviceProvider
                    .GetRequiredKeyedService<IHttpClientProvider>(connectionName);

                var statusService = serviceProvider
                    .GetRequiredKeyedService<IConnectionStatusService>(connectionName);

                var logger = serviceProvider
                    .GetRequiredService<ILogger<HttpRestApiClient>>();

                var jsonOptions = serviceProvider
                    .GetKeyedService<JsonSerializerOptions>(connectionName);

                return new HttpRestApiClient(
                    httpClientProvider,
                    statusService,
                    logger,
                    jsonOptions
                    );
            });

        return services;
    }

    private static string GetConnectionName(object? serviceKey)
    {
        return serviceKey as string
            ?? throw new InvalidOperationException(
                "The HTTP connection service key must be a non-empty string."
                );
    }
}

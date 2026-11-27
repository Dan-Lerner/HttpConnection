using HttpConnection.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace HttpConnection.Monitoring;

public static class ConnectionMonitorServiceCollectionExtensions
{
    /// <summary>
    /// Starts a monitor for the keyed REST client using that client's status service.
    /// Register one monitor per key. The REST client must have status tracking enabled.
    /// </summary>
    public static IServiceCollection AddConnectionMonitor(
        this IServiceCollection services,
        string connectionName,
        IConfigurationSection configuration
        )
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionName);
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton<TimeProvider>(TimeProvider.System);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<
            IValidateOptions<ConnectionMonitorOptions>,
            ConnectionMonitorOptionsValidator
            >());

        services.AddOptions<ConnectionMonitorOptions>(connectionName)
            .Bind(configuration)
            .ValidateOnStart();

        services.AddKeyedSingleton<IPingService>(connectionName, (serviceProvider, _) =>
        {
            var options = serviceProvider
                .GetRequiredService<IOptionsMonitor<ConnectionMonitorOptions>>()
                .Get(connectionName);

            var client = serviceProvider
                .GetRequiredKeyedService<HttpRestApiClient>(connectionName);

            var statusService = serviceProvider
                .GetRequiredKeyedService<IConnectionStatusService>(connectionName);

            return new PingService(
                client,
                statusService,
                options,
                serviceProvider.GetRequiredService<TimeProvider>(),
                serviceProvider.GetRequiredService<ILogger<PingService>>()
                );
        });

        services.AddSingleton<IHostedService>(serviceProvider => (PingService)serviceProvider
            .GetRequiredKeyedService<IPingService>(connectionName));

        return services;
    }
}

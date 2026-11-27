using HttpConnection.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;

namespace HttpConnection.Monitoring;

internal sealed class PingService : BackgroundService, IPingService
{
    #region Fields

    private readonly HttpRestApiClient _client;
    private readonly IConnectionStatusService _statusService;
    private readonly ConnectionMonitorOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PingService> _logger;

    private readonly Channel<byte> _changed = Channel.CreateBounded<byte>(
        new BoundedChannelOptions(1)
        {
            SingleReader = true,
            SingleWriter = false,
            FullMode = BoundedChannelFullMode.DropWrite
        });

    #endregion

    #region Constructors

    public PingService(
        HttpRestApiClient client,
        IConnectionStatusService statusService,
        ConnectionMonitorOptions options,
        TimeProvider timeProvider,
        ILogger<PingService> logger
        )
    {
        _client = client;
        _statusService = statusService;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    #endregion

    #region Public methods

    public async Task<ConnectionRequestOutcome> PingAsync(CancellationToken ct)
    {
        try
        {
            await _client
                .GetContentAnonymousAsync(
                    _options.ProbeEndpoint,
                    TimeSpan.FromSeconds(_options.ProbeTimeoutSeconds),
                    ct
                    )
                .ConfigureAwait(false);

            return ConnectionRequestOutcome.Success;
        }
        catch (OperationCanceledException)
        when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRestResponseException)
        {
            return ConnectionRequestOutcome.HttpError;
        }
        catch (TimeoutException)
        {
            return ConnectionRequestOutcome.Timeout;
        }
        catch (Exception exception)
        when (exception is HttpRequestException or IOException)
        {
            return ConnectionRequestOutcome.TransportError;
        }
        catch (Exception exception)
        when (exception is not OutOfMemoryException)
        {
            _logger.LogWarning(exception, "Connection monitor probe failed unexpectedly.");

            return ConnectionRequestOutcome.ProcessingError;
        }
    }

    #endregion

    #region Overrides

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
            return Task.CompletedTask;

        return Task.Run(() => RunAsync(stoppingToken), CancellationToken.None);
    }

    #endregion

    #region Event handlers

    private void OnRequestCompleted(object? sender, ConnectionRequestResult result)
    {
        _changed.Writer.TryWrite(0);
    }

    #endregion

    #region Private methods

    private async Task RunAsync(CancellationToken stoppingToken)
    {
        var schedule = new ConnectionMonitorSchedule(_options, _timeProvider);

        _statusService.RequestCompleted += OnRequestCompleted;

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConnectionStatus status = _statusService.Status;
                TimeSpan remaining = schedule.GetDelay(status);

                if (remaining > TimeSpan.Zero)
                {
                    await WaitForChangeOrDueAsync(remaining, stoppingToken)
                        .ConfigureAwait(false);

                    continue;
                }

                // Recalculate if a request completed while the deadline was checked.
                if (!ReferenceEquals(status, _statusService.Status))
                    continue;

                ConnectionRequestOutcome outcome = await PingAsync(stoppingToken)
                    .ConfigureAwait(false);

                schedule.OnProbeCompleted(_statusService.Status, outcome);
            }
        }
        catch (OperationCanceledException)
        when (stoppingToken.IsCancellationRequested)
        { }
        finally
        {
            _statusService.RequestCompleted -= OnRequestCompleted;
            _changed.Writer.TryComplete();
        }
    }

    private async Task WaitForChangeOrDueAsync(
        TimeSpan remaining,
        CancellationToken stoppingToken
        )
    {
        using var waitCancellation =
            CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);

        Task delay = Task.Delay(
            remaining,
            _timeProvider,
            waitCancellation.Token
            );
        Task signal = _changed.Reader
            .ReadAsync(waitCancellation.Token)
            .AsTask();

        try
        {
            await Task.WhenAny(delay, signal)
                .ConfigureAwait(false);
        }
        finally
        {
            await waitCancellation
                .CancelAsync()
                .ConfigureAwait(false);

            try
            {
                await Task.WhenAll(delay, signal)
                    .ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            when (waitCancellation.IsCancellationRequested)
            { }
        }

        stoppingToken.ThrowIfCancellationRequested();
    }

    #endregion
}

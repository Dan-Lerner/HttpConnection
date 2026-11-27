namespace HttpConnection.Monitoring;

internal sealed class ConnectionMonitorSchedule
{
    #region Fields

    private readonly ConnectionMonitorOptions _options;
    private readonly TimeProvider _timeProvider;
    private bool _initialized;
    private bool _observedOnline;
    private DateTimeOffset? _observedSuccess;
    private DateTimeOffset? _observedOfflineSince;
    private long _scheduledAt;
    private TimeSpan _scheduledDelay;
    private long? _lastProbeAt;
    private double _lastRetrySeconds;

    #endregion

    #region Constructors

    public ConnectionMonitorSchedule(
        ConnectionMonitorOptions options,
        TimeProvider timeProvider
        )
    {
        _options = options;
        _timeProvider = timeProvider;
    }

    #endregion

    #region Public methods

    public TimeSpan GetDelay(ConnectionStatus status)
    {
        if (!_initialized)
        {
            _initialized = true;
            Remember(status);
            Schedule(GetOnlineDelay(status));
        }
        else
        {
            bool newSuccess = status.LastSuccessfulRequestAt != _observedSuccess;
            bool onlineChanged = status.Online != _observedOnline;
            bool outageChanged = status.OfflineSince != _observedOfflineSince;
            Remember(status);

            if (newSuccess)
                _lastRetrySeconds = 0;

            if (status.Online)
            {
                if (newSuccess || onlineChanged)
                {
                    _lastRetrySeconds = 0;
                    Schedule(GetOnlineDelay(status));
                }
            }
            else if (onlineChanged || outageChanged || newSuccess)
            {
                // Repeated failures within this outage leave the deadline unchanged.
                ScheduleInitialRetry();
            }
        }

        TimeSpan remaining = _scheduledDelay
            - _timeProvider.GetElapsedTime(_scheduledAt);

        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    public void OnProbeCompleted(
        ConnectionStatus status,
        ConnectionRequestOutcome outcome
        )
    {
        bool newSuccess = status.LastSuccessfulRequestAt != _observedSuccess;
        bool newOutage = _observedOfflineSince.HasValue
            && status.OfflineSince != _observedOfflineSince;

        if (newSuccess || newOutage)
            _lastRetrySeconds = 0;

        Remember(status);
        _lastProbeAt = _timeProvider.GetTimestamp();

        if (status.Online)
        {
            _lastRetrySeconds = 0;
            Schedule(GetOnlineDelay(status));
        }
        else if (outcome is ConnectionRequestOutcome.Timeout
            or ConnectionRequestOutcome.TransportError)
        {
            _lastRetrySeconds = _lastRetrySeconds == 0
                ? _options.InitialRetryIntervalSeconds
                : Math.Min(
                    _lastRetrySeconds * _options.RetryMultiplier,
                    _options.MaxRetryIntervalSeconds
                    );

            Schedule(TimeSpan.FromSeconds(_lastRetrySeconds));
        }
        else
        {
            // An inconclusive probe or a newer ordinary failure gets a bounded retry.
            ScheduleInitialRetry();
        }
    }

    #endregion

    #region Private methods

    private void Remember(ConnectionStatus status)
    {
        _observedOnline = status.Online;
        _observedSuccess = status.LastSuccessfulRequestAt;
        _observedOfflineSince = status.OfflineSince;
    }

    private void Schedule(TimeSpan delay)
    {
        _scheduledAt = _timeProvider.GetTimestamp();
        _scheduledDelay = delay;
    }

    private void ScheduleInitialRetry()
    {
        _lastRetrySeconds = _options.InitialRetryIntervalSeconds;
        Schedule(TimeSpan.FromSeconds(_lastRetrySeconds));
    }

    private TimeSpan GetOnlineDelay(ConnectionStatus status)
    {
        TimeSpan idle = TimeSpan.FromSeconds(_options.IdleIntervalSeconds);
        TimeSpan remaining = TimeSpan.Zero;

        if (status.Online
            && status.LastSuccessfulRequestAt is DateTimeOffset lastSuccess)
        {
            TimeSpan age = _timeProvider.GetUtcNow() - lastSuccess;
            remaining = idle - (age < TimeSpan.Zero ? TimeSpan.Zero : age);
        }

        if (_lastProbeAt is long probeAt)
        {
            TimeSpan probeRemaining = idle - _timeProvider.GetElapsedTime(probeAt);
            remaining = remaining > probeRemaining ? remaining : probeRemaining;
        }

        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    #endregion
}

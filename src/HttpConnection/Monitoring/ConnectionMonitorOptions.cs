namespace HttpConnection.Monitoring;

public sealed class ConnectionMonitorOptions
{
    /// <summary>Root configuration section containing monitor settings.</summary>
    public const string SECTION_NAME = "ConnectionMonitor";

    /// <summary>Whether the background HTTP reachability monitor runs.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Relative or absolute HTTP endpoint for anonymous GET probes.</summary>
    public string ProbeEndpoint { get; set; } = "/health";

    /// <summary>Seconds between successful activity and the next probe.</summary>
    public int IdleIntervalSeconds { get; set; } = 60;

    /// <summary>Seconds before the first retry after an observed connection loss.</summary>
    public int InitialRetryIntervalSeconds { get; set; } = 5;

    /// <summary>Factor applied after each failed monitor probe.</summary>
    public double RetryMultiplier { get; set; } = 2;

    /// <summary>Maximum seconds between failed monitor probes.</summary>
    public int MaxRetryIntervalSeconds { get; set; } = 60;

    /// <summary>Seconds allowed for one anonymous monitor probe.</summary>
    public int ProbeTimeoutSeconds { get; set; } = 5;
}

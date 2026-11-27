namespace HttpConnection;

public enum ConnectionRequestOutcome
{
    /// <summary>The HTTP call and required response processing succeeded.</summary>
    Success,

    /// <summary>The server returned a non-successful HTTP status.</summary>
    HttpError,

    /// <summary>The underlying HTTP operation timed out.</summary>
    Timeout,

    /// <summary>The HTTP transport or response stream failed.</summary>
    TransportError,

    /// <summary>The caller canceled the operation.</summary>
    Canceled,

    /// <summary>Another error prevented completion of the REST operation.</summary>
    ProcessingError
}

namespace HttpConnection;

internal sealed class HttpRequestExecution
{
    /// <summary>
    /// Associates the REST operation with the outgoing request.
    /// </summary>
    internal static readonly HttpRequestOptionsKey<HttpRequestExecution> Key =
        new("HttpConnection.RequestExecution");

    /// <summary>
    /// Whether token acquisition failed before the request reached the transport.
    /// </summary>
    internal bool TokenAcquisitionFailed { get; set; }
}

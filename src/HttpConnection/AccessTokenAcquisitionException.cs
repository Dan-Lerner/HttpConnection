namespace HttpConnection;

/// <summary>Indicates that acquiring an access token failed before the resource request was sent.</summary>
public sealed class AccessTokenAcquisitionException :
    Exception
{
    internal AccessTokenAcquisitionException(Exception innerException)
        : base("Failed to acquire an access token.", innerException)
    {
    }

    /// <summary>Indicates that token acquisition failed because its time limit expired.</summary>
    public bool IsTimeout
    {
        get
        {
            return InnerException is TimeoutException
                or OperationCanceledException { InnerException: TimeoutException };
        }
    }
}

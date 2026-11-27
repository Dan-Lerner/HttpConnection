namespace HttpConnection;

internal static class AnonymousRequestOptions
{
    private static readonly HttpRequestOptionsKey<bool> _skipAccessTokenKey =
        new("HttpConnection.SkipAccessToken");

    internal static void MarkAnonymous(HttpRequestMessage request)
    {
        request.Options.Set(_skipAccessTokenKey, true);
    }

    internal static bool IsAnonymous(HttpRequestMessage request)
    {
        return request.Options.TryGetValue(_skipAccessTokenKey, out bool skipAccessToken)
            && skipAccessToken;
    }
}

using HttpConnection.Interfaces;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace HttpConnection;

public sealed class HttpRestApiClient
{
    #region Constants

    private const string CLIENT_NOT_INITIALIZED_MESSAGE =
        "HttpClient is not initialized.";

    private const string REQUEST_TIMEOUT_MESSAGE =
        "HTTP request timed out.";

    #endregion

    #region Fields

    private readonly IHttpClientProvider _clientProvider;
    private readonly IConnectionStatusService? _connectionStatusService;
    private readonly ILogger<HttpRestApiClient>? _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    #endregion

    #region Constructors

    public HttpRestApiClient(
        IHttpClientProvider clientProvider,
        IConnectionStatusService? connectionStatusService,
        ILogger<HttpRestApiClient>? logger,
        JsonSerializerOptions? jsonOptions
        )
    {
        ArgumentNullException.ThrowIfNull(clientProvider);

        _clientProvider = clientProvider;
        _connectionStatusService = connectionStatusService;
        _logger = logger;
        _jsonOptions = jsonOptions == null
            ? new JsonSerializerOptions(JsonSerializerDefaults.Web)
            : jsonOptions;
    }

    #endregion

    #region Public methods

    public async Task<string> GetContentAsync(
        string endpoint,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        return await ExecuteAsync(
            (client, execution, token) => SendRequestAsync(
                client,
                HttpMethod.Get,
                endpoint,
                execution,
                token
                ),
            static (response, token) => response.Content.ReadAsStringAsync(token),
            ct
            )
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Gets response content without using the automatic bearer token provider.
    /// </summary>
    public async Task<string> GetContentAnonymousAsync(
        string endpoint,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        return await ProcessGetAnonymousContentAsync(
            endpoint,
            null,
            ct
            )
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Gets response content anonymously within the specified request deadline.
    /// </summary>
    public async Task<string> GetContentAnonymousAsync(
        string endpoint,
        TimeSpan timeout,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        if (timeout <= TimeSpan.Zero
            || timeout.TotalMilliseconds > int.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout));
        }

        return await ProcessGetAnonymousContentAsync(
            endpoint,
            timeout,
            ct
            )
            .ConfigureAwait(false);
    }

    public async Task<T> GetJsonAsync<T>(
        string endpoint,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        return await ExecuteAsync(
            (client, execution, token) => SendRequestAsync(
                client,
                HttpMethod.Get,
                endpoint,
                execution,
                token
                ),
            ReadJsonAsync<T>,
            ct
            )
            .ConfigureAwait(false);
    }

    public async Task PostContentAsync(
        string endpoint,
        HttpContent content,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        ArgumentNullException.ThrowIfNull(content);

        await ExecuteAsync(
            (client, execution, token) => SendContentRequestAsync(
                client,
                HttpMethod.Post,
                endpoint,
                content,
                execution,
                token
                ),
            ct
            )
            .ConfigureAwait(false);
    }

    public async Task<T> PostContentAsync<T>(
        string endpoint,
        HttpContent content,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        ArgumentNullException.ThrowIfNull(content);

        return await ExecuteAsync(
            (client, execution, token) => SendContentRequestAsync(
                client,
                HttpMethod.Post,
                endpoint,
                content,
                execution,
                token
                ),
            ReadJsonAsync<T>,
            ct
            )
            .ConfigureAwait(false);
    }

    public async Task PutContentAsync(
        string endpoint,
        HttpContent content,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        ArgumentNullException.ThrowIfNull(content);

        await ExecuteAsync(
            (client, execution, token) => SendContentRequestAsync(
                client,
                HttpMethod.Put,
                endpoint,
                content,
                execution,
                token
                ),
            ct
            )
            .ConfigureAwait(false);
    }

    public async Task<T> PutContentAsync<T>(
        string endpoint,
        HttpContent content,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        ArgumentNullException.ThrowIfNull(content);

        return await ExecuteAsync(
            (client, execution, token) => SendContentRequestAsync(
                client,
                HttpMethod.Put,
                endpoint,
                content,
                execution,
                token
                ),
            ReadJsonAsync<T>,
            ct
            )
            .ConfigureAwait(false);
    }

    public async Task PostJsonAsync(
        string endpoint,
        object? value,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        await ExecuteAsync(
            (client, execution, token) => SendJsonRequestAsync(
                client,
                HttpMethod.Post,
                endpoint,
                value,
                execution,
                token
                ),
            ct
            )
            .ConfigureAwait(false);
    }

    public async Task<T> PostJsonAsync<T>(
        string endpoint,
        object? value,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        return await ExecuteAsync(
            (client, execution, token) => SendJsonRequestAsync(
                client,
                HttpMethod.Post,
                endpoint,
                value,
                execution,
                token
                ),
            ReadJsonAsync<T>,
            ct
            )
            .ConfigureAwait(false);
    }

    public async Task PutJsonAsync(
        string endpoint,
        object? value,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        await ExecuteAsync(
            (client, execution, token) => SendJsonRequestAsync(
                client,
                HttpMethod.Put,
                endpoint,
                value,
                execution,
                token
                ),
            ct
            )
            .ConfigureAwait(false);
    }

    public async Task<T> PutJsonAsync<T>(
        string endpoint,
        object? value,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        return await ExecuteAsync(
            (client, execution, token) => SendJsonRequestAsync(
                client,
                HttpMethod.Put,
                endpoint,
                value,
                execution,
                token
                ),
            ReadJsonAsync<T>,
            ct
            )
            .ConfigureAwait(false);
    }

    public async Task DeleteAsync(
        string endpoint,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        await ExecuteAsync(
            (client, execution, token) => SendRequestAsync(
                client,
                HttpMethod.Delete,
                endpoint,
                execution,
                token
                ),
            ct
            )
            .ConfigureAwait(false);
    }

    public async Task<T> DeleteAsync<T>(
        string endpoint,
        CancellationToken ct
        )
    {
        ValidateEndpoint(endpoint);

        return await ExecuteAsync(
            (client, execution, token) => SendRequestAsync(
                client,
                HttpMethod.Delete,
                endpoint,
                execution,
                token
                ),
            ReadJsonAsync<T>,
            ct
            )
            .ConfigureAwait(false);
    }

    #endregion

    #region Private methods

    private async Task ExecuteAsync(
        Func<HttpClient, HttpRequestExecution, CancellationToken, Task<HttpResponseMessage>> sendRequest,
        CancellationToken ct
        )
    {
        await ExecuteAsync(
            sendRequest,
            static (_, _) => Task.FromResult(true),
            ct
            )
            .ConfigureAwait(false);
    }

    private static Task<HttpResponseMessage> SendRequestAsync(
        HttpClient client,
        HttpMethod method,
        string endpoint,
        HttpRequestExecution execution,
        CancellationToken ct
        )
    {
        return SendRequestAsync(
            client,
            method,
            endpoint,
            null,
            false,
            execution,
            ct
            );
    }

    private async Task<string> ProcessGetAnonymousContentAsync(
        string endpoint,
        TimeSpan? timeout,
        CancellationToken callerCt
        )
    {
        long? responseVersionAtStart = _connectionStatusService?.Status.ResponseVersion;

        return await ExecuteAsync(
            (client, _, token) => SendAnonymousRequestAsync(
                client,
                endpoint,
                token
                ),
            static (response, token) => response.Content.ReadAsStringAsync(token),
            timeout,
            callerCt,
            responseVersionAtStart
            )
            .ConfigureAwait(false);
    }

    private static async Task<HttpResponseMessage> SendAnonymousRequestAsync(
        HttpClient client,
        string endpoint,
        CancellationToken ct
        )
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        AnonymousRequestOptions.MarkAnonymous(request);

        return await client
            .SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                ct
                )
            .ConfigureAwait(false);
    }

    private static Task<HttpResponseMessage> SendContentRequestAsync(
        HttpClient client,
        HttpMethod method,
        string endpoint,
        HttpContent content,
        HttpRequestExecution execution,
        CancellationToken ct
        )
    {
        return SendRequestAsync(
            client,
            method,
            endpoint,
            content,
            true,
            execution,
            ct
            );
    }

    private async Task<HttpResponseMessage> SendJsonRequestAsync(
        HttpClient client,
        HttpMethod method,
        string endpoint,
        object? value,
        HttpRequestExecution execution,
        CancellationToken ct
        )
    {
        JsonContent content = JsonContent.Create(
            value,
            null,
            _jsonOptions
            );

        return await SendRequestAsync(
            client,
            method,
            endpoint,
            content,
            false,
            execution,
            ct
            )
            .ConfigureAwait(false);
    }

    private static async Task<HttpResponseMessage> SendRequestAsync(
        HttpClient client,
        HttpMethod method,
        string endpoint,
        HttpContent? content,
        bool leaveContentOpen,
        HttpRequestExecution execution,
        CancellationToken ct
        )
    {
        using var request = new HttpRequestMessage(method, endpoint)
        {
            Content = content
        };
        request.Options.Set(HttpRequestExecution.Key, execution);

        try
        {
            return await client
                .SendAsync(
                    request,
                    HttpCompletionOption.ResponseHeadersRead,
                    ct
                    )
                .ConfigureAwait(false);
        }
        finally
        {
            if (leaveContentOpen)
                request.Content = null;
        }
    }

    private Task<T> ExecuteAsync<T>(
        Func<HttpClient, HttpRequestExecution, CancellationToken, Task<HttpResponseMessage>> sendRequest,
        Func<HttpResponseMessage, CancellationToken, Task<T>> readResponse,
        CancellationToken ct
        )
    {
        return ExecuteAsync(
            sendRequest,
            readResponse,
            null,
            ct,
            null
            );
    }

    private async Task<T> ExecuteAsync<T>(
        Func<HttpClient, HttpRequestExecution, CancellationToken, Task<HttpResponseMessage>> sendRequest,
        Func<HttpResponseMessage, CancellationToken, Task<T>> readResponse,
        TimeSpan? timeout,
        CancellationToken callerCt,
        long? responseVersionAtStart
        )
    {
        HttpClient client = _clientProvider.Client
            ?? throw new InvalidOperationException(CLIENT_NOT_INITIALIZED_MESSAGE);

        TimeSpan effectiveTimeout = client.Timeout;
        if (timeout.HasValue
            && (effectiveTimeout == Timeout.InfiniteTimeSpan
                || timeout.Value < effectiveTimeout))
        {
            effectiveTimeout = timeout.Value;
        }

        using var deadline = new CancellationTokenSource(effectiveTimeout);
        using var requestCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            callerCt,
            deadline.Token
            );

        var execution = new HttpRequestExecution();
        CancellationToken requestCt = requestCancellation.Token;
        ConnectionRequestOutcome outcome = ConnectionRequestOutcome.ProcessingError;
        DateTimeOffset? responseAt = null;
        HttpStatusCode? statusCode = null;
        string? message = null;

        try
        {
            using HttpResponseMessage response = await sendRequest(client, execution, requestCt)
                .ConfigureAwait(false);

            responseAt = DateTimeOffset.UtcNow;
            statusCode = response.StatusCode;
            message = response.ReasonPhrase;
            requestCt.ThrowIfCancellationRequested();

            if (!response.IsSuccessStatusCode)
            {
                string? responseContent = await ReadErrorContentAsync(
                    response,
                    requestCt
                    )
                    .ConfigureAwait(false);

                requestCt.ThrowIfCancellationRequested();

                HttpRestResponseException exception =
                    HttpRestResponseExceptionFactory.Create<T>(
                        response.StatusCode,
                        response.ReasonPhrase,
                        responseContent,
                        _jsonOptions
                        );

                _logger?.LogWarning(
                    "HTTP request failed with status {StatusCode}: {ReasonPhrase}.",
                    (int)response.StatusCode,
                    response.ReasonPhrase
                    );

                outcome = ConnectionRequestOutcome.HttpError;

                throw exception;
            }

            T result = await readResponse(
                response,
                requestCt
                )
                .ConfigureAwait(false);

            requestCt.ThrowIfCancellationRequested();
            outcome = ConnectionRequestOutcome.Success;

            return result;
        }
        catch (OperationCanceledException exception)
        when (callerCt.IsCancellationRequested)
        {
            outcome = ConnectionRequestOutcome.Canceled;
            message = exception.Message;

            throw;
        }
        catch (OperationCanceledException exception)
        when (deadline.IsCancellationRequested
            || exception.InnerException is TimeoutException)
        {
            outcome = ConnectionRequestOutcome.Timeout;
            message = exception.Message;

            _logger?.LogWarning(exception, REQUEST_TIMEOUT_MESSAGE);

            throw new TimeoutException(
                REQUEST_TIMEOUT_MESSAGE,
                exception
                );
        }
        catch (TimeoutException exception) when (execution.TokenAcquisitionFailed)
        {
            outcome = ConnectionRequestOutcome.Timeout;
            message = exception.Message;
            _logger?.LogWarning(exception, "Access token acquisition timed out.");
            throw;
        }
        catch (Exception exception) when (execution.TokenAcquisitionFailed)
        {
            message = exception.Message;
            _logger?.LogWarning(exception, "Access token acquisition failed.");
            throw;
        }
        catch (HttpRequestException exception)
        when (exception is not HttpRestResponseException)
        {
            outcome = ConnectionRequestOutcome.TransportError;
            message = exception.Message;

            _logger?.LogWarning(exception, "HTTP transport failed.");

            throw;
        }
        catch (IOException exception)
        {
            outcome = ConnectionRequestOutcome.TransportError;
            message = exception.Message;

            _logger?.LogWarning(
                exception,
                "HTTP response content could not be read."
                );

            throw;
        }
        catch (Exception exception)
        when (exception is JsonException or NotSupportedException)
        {
            message = exception.Message;

            _logger?.LogWarning(
                exception,
                "HTTP content could not be converted to the requested JSON type."
                );

            throw;
        }
        catch (Exception exception)
        when (outcome == ConnectionRequestOutcome.ProcessingError)
        {
            message = exception.Message;
            throw;
        }
        finally
        {
            ReportResult(
                outcome,
                responseAt,
                statusCode,
                message,
                responseVersionAtStart,
                !execution.TokenAcquisitionFailed
                );
        }
    }

    private async Task<T> ReadJsonAsync<T>(
        HttpResponseMessage response,
        CancellationToken ct
        )
    {
        T? value = await response.Content
            .ReadFromJsonAsync<T>(
                _jsonOptions,
                ct
                )
            .ConfigureAwait(false);

        if (value == null)
        {
            throw new JsonException(
                $"HTTP response content for {typeof(T).FullName} is null."
                );
        }

        return value;
    }

    private static async Task<string?> ReadErrorContentAsync(
        HttpResponseMessage response,
        CancellationToken ct
        )
    {
        if (response.Content.Headers.ContentLength == 0)
            return null;

        string content = await response.Content
            .ReadAsStringAsync(ct)
            .ConfigureAwait(false);

        return content.Length == 0
            ? null
            : content;
    }

    private void ReportResult(
        ConnectionRequestOutcome outcome,
        DateTimeOffset? responseAt,
        HttpStatusCode? statusCode,
        string? message,
        long? responseVersionAtStart,
        bool affectsReachability
        )
    {
        if (_connectionStatusService == null)
            return;

        var result = new ConnectionRequestResult(
            outcome,
            DateTimeOffset.UtcNow,
            responseAt,
            statusCode,
            message
            )
        {
            ResponseVersionAtStart = responseVersionAtStart,
            AffectsReachability = affectsReachability
        };

        try
        {
            _connectionStatusService.SetResult(result);
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(exception, "HTTP request result reporting failed.");
        }
    }

    private static void ValidateEndpoint(string endpoint)
        => ArgumentException.ThrowIfNullOrWhiteSpace(endpoint);

    #endregion
}

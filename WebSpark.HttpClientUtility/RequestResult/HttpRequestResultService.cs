using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using WebSpark.HttpClientUtility.CurlService;
using WebSpark.HttpClientUtility.Streaming;
using WebSpark.HttpClientUtility.Utilities.Logging;

namespace WebSpark.HttpClientUtility.RequestResult;


/// <summary>
/// The HttpRequestResultService class serves as the core service for sending HTTP requests.
/// </summary>
/// <remarks>
/// This service implements standardized logging and error handling patterns
/// to ensure consistent behavior across all HTTP requests.
/// </remarks>
public class HttpRequestResultService(
    ILogger<HttpRequestResultService> _logger,
    IConfiguration _configuration,
    HttpClient httpClient) : IHttpRequestResultService, IDisposable, IAsyncDisposable
{
    private bool _disposed;
    private readonly HttpClient _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    private readonly ILogger<HttpRequestResultService> _logger = _logger ?? throw new ArgumentNullException(nameof(_logger));
    private readonly CurlCommandSaver _curlCommandSaver = new(_logger, _configuration);
    // Streaming configuration - GetValue<T> for primitive types is trim-safe
    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "GetValue<long> is safe for primitive types - no reflection needed")]
    private readonly long _streamingThreshold = _configuration?.GetValue<long>("HttpClient:StreamingThreshold") ?? 10 * 1024 * 1024; // 10 MB default

    [RequiresUnreferencedCode("JSON serialization uses reflection. For AOT scenarios, use System.Text.Json source generators.")]
    [RequiresDynamicCode("JSON serialization may require runtime code generation. For AOT scenarios, use System.Text.Json source generators.")]
    private async Task<HttpRequestResult<T>> ProcessHttpResponseAsync<T>(HttpResponseMessage? response, HttpRequestResult<T> httpSendResults, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(httpSendResults);

        if (response is null)
        {
            httpSendResults.StatusCode = HttpStatusCode.InternalServerError;
            httpSendResults.AddError("Response was null");
            return httpSendResults;
        }

        httpSendResults.StatusCode = response.StatusCode;

        // Log response details
        LoggingUtility.LogRequestCompletion(
            _logger,
            httpSendResults.RequestMethod.Method,
            httpSendResults.RequestPath,
            (int)response.StatusCode,
            httpSendResults.ElapsedMilliseconds,
            httpSendResults.CorrelationId);        // Use StreamingHelper for efficient processing of large responses
        try
        {
            var jsonOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
                NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString,
                IgnoreReadOnlyFields = true,
                AllowTrailingCommas = true,
                ReadCommentHandling = JsonCommentHandling.Skip,
                MaxDepth = 32,
            };

            // Use StreamingHelper to process the response efficiently
            httpSendResults.ResponseResults = await StreamingHelper.ProcessResponseAsync<T>(
                response,
                _streamingThreshold,
                jsonOptions,
                _logger,
                httpSendResults.CorrelationId,
                ct).ConfigureAwait(false);

            if (httpSendResults.ResponseResults == null)
            {
                httpSendResults.AddError("Failed to deserialize response to expected type");
            }
        }
        catch (JsonException ex)
        {
            // Create rich context for this exception
            var contextData = new Dictionary<string, object>
            {
                ["ResponseStatusCode"] = response.StatusCode,
                ["ResponseContentLength"] = response.Content.Headers.ContentLength ?? 0,
                ["ExpectedType"] = typeof(T).Name
            };

            // Log with rich context
            ErrorHandlingUtility.LogException(
                ex,
                _logger,
                "JSON Deserialization",
                httpSendResults.CorrelationId,
                contextData);

            // Add to error list with context
            httpSendResults.ProcessException(ex, "Failed to deserialize response");
        }

        return httpSendResults;
    }

    private static void ValidateHttpSendResults(HttpRequestResultBase httpSendResults)
    {
        if (httpSendResults == null)
        {
            throw new ArgumentNullException(nameof(httpSendResults), "The 'httpSendResults' parameter cannot be null.");
        }

        if (string.IsNullOrWhiteSpace(httpSendResults.RequestPath))
        {
            throw new ArgumentException("The 'RequestPath' property in 'httpSendResults' cannot be null, empty, or whitespace.", nameof(httpSendResults.RequestPath));
        }
    }

    /// <summary>
    /// Creates an HTTP request message from the provided request result base.
    /// </summary>
    /// <param name="httpSendResults">The HTTP request result base containing request details</param>
    /// <returns>A configured HttpRequestMessage ready to be sent</returns>
    public HttpRequestMessage CreateHttpRequest(HttpRequestResultBase httpSendResults)
    {
        ArgumentNullException.ThrowIfNull(httpSendResults);

        var request = new HttpRequestMessage(httpSendResults.RequestMethod, httpSendResults.RequestPath);

        // Add the correlation ID as a header for distributed tracing
        request.Headers.Add("X-Correlation-ID", httpSendResults.CorrelationId);

        if (httpSendResults.RequestHeaders != null)
        {
            foreach (var header in httpSendResults.RequestHeaders)
            {
                request.Headers.Add(header.Key, header.Value);
            }
        }

        if (request.Headers.UserAgent.Count == 0)
        {
            request.Headers.TryAddWithoutValidation("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/58.0.3029.110 Safari/537.3");
        }

        request.Headers.Add("Accept", "application/json");
        request.Headers.Add("Accept-Language", "en-US,en;q=0.9");

        if (httpSendResults.RequestBody != null)
        {
            request.Content = httpSendResults.RequestBody;
        }

        return request;
    }

    /// <summary>
    /// Makes a request to the specified URL and returns the response.
    /// </summary>
    /// <typeparam name="T">The type of the expected response data.</typeparam>
    /// <param name="httpSendResults">A container for the URL to make the GET request to, and the expected response data.</param>
    /// <param name="memberName">Name of the calling member (automatically populated)</param>
    /// <param name="filePath">File path of the calling code (automatically populated)</param>
    /// <param name="lineNumber">Line number of the calling code (automatically populated)</param>
    /// <param name="ct">The cancellation token to cancel the operation.</param>
    /// <returns>A container for the response data and any relevant error information.</returns>
    /// <remarks>
    /// This method implements a standardized error handling strategy:
    /// 1. Network errors (HttpRequestException) are logged as errors and returned as ServiceUnavailable
    /// 2. Timeouts (TaskCanceledException) are logged as warnings and returned as RequestTimeout
    /// 3. Server errors (5xx) are logged as errors and returned with original status code
    /// 4. Client errors (4xx) are logged as warnings and returned with original status code
    /// 5. Unexpected errors are logged as critical and returned as InternalServerError
    /// </remarks>
    [RequiresUnreferencedCode("JSON serialization uses reflection. For AOT scenarios, use System.Text.Json source generators.")]
    [RequiresDynamicCode("JSON serialization may require runtime code generation. For AOT scenarios, use System.Text.Json source generators.")]
    public async Task<HttpRequestResult<T>> HttpSendRequestResultAsync<T>(
        HttpRequestResult<T> httpSendResults,
        [CallerMemberName] string memberName = "",
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(httpSendResults);

        // Start timing the operation
        var stopwatch = Stopwatch.StartNew();

        try
        {
            // Log the beginning of the request
            LoggingUtility.LogRequestStart(
                _logger,
                httpSendResults.RequestMethod.Method,
                httpSendResults.RequestPath,
                httpSendResults.CorrelationId);

            // Store caller context information
            httpSendResults.RequestContext["CallerMemberName"] = memberName;
            httpSendResults.RequestContext["CallerFilePath"] = filePath;
            httpSendResults.RequestContext["CallerLineNumber"] = lineNumber;

            // Step 1: Validate input data
            ValidateHttpSendResults(httpSendResults);

            // Step 2: Create the HTTP request with JSON content
            using var request = CreateHttpRequest(httpSendResults);

            // Ensure JSON content type
            if (request.Content != null && request.Content.Headers.ContentType?.MediaType != "application/json")
            {
                request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
            }

            // Step 3: Build the curl command for debugging
            var curlCommand = new StringBuilder();
            curlCommand.Append("curl -X ");
            curlCommand.Append(request.Method.Method);
            curlCommand.Append(" '").Append(request.RequestUri).Append("'");

            // Add headers to the curl command
            foreach (var header in request.Headers)
            {
                // Skip correlation ID in the curl command for brevity
                if (header.Key.Equals("X-Correlation-ID", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                curlCommand.Append(" -H '").Append(header.Key).Append(": ").Append(string.Join(",", header.Value)).Append("'");
            }

            // Add content type header for JSON in curl
            curlCommand.Append(" -H 'Content-Type: application/json'");

            // Add request body to the curl command if it's a POST, PUT, or PATCH request
            if (request.Content != null)
            {
                // Read content string ONCE and preserve original for the actual request
                var contentString = await request.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

                // Recreate the content so it can be sent with the actual HTTP request
                // This prevents the "stream already consumed" issue
                var originalContentType = request.Content.Headers.ContentType;
                var encoding = originalContentType?.CharSet != null 
                    ? Encoding.GetEncoding(originalContentType.CharSet) 
                    : Encoding.UTF8;

                request.Content = new StringContent(
                    contentString,
                    encoding,
                    originalContentType?.MediaType ?? "application/json");

                curlCommand.Append(" -d '").Append(contentString.Replace("'", "\\'")).Append("'");

                if (httpSendResults.IsDebugEnabled)
                {
                    _logger.LogDebug(
                        "Request Content [CorrelationId: {CorrelationId}]: {Content}",
                        httpSendResults.CorrelationId,
                        contentString);
                }
            }

            // Save the curl command for debugging
            await _curlCommandSaver.SaveCurlCommandAsync(request, memberName, filePath, lineNumber).ConfigureAwait(false);

            // Step 4: Send the HTTP request
            _logger.LogDebug(
                "Sending HTTP {Method} request to {Url} [CorrelationId: {CorrelationId}]",
                request.Method.Method,
                LoggingUtility.SanitizeUrl(request.RequestUri?.ToString() ?? string.Empty),
                httpSendResults.CorrelationId);

            HttpResponseMessage? response = await _httpClient.SendAsync(request, ct).ConfigureAwait(false);

            // Step 5: Handle response - HttpClient automatically follows redirects when AllowAutoRedirect=true
            // The final response after following redirects is what we receive here
            // If we still get a redirect status, log it for diagnostic purposes
            if (response?.StatusCode == HttpStatusCode.MovedPermanently || 
                response?.StatusCode == HttpStatusCode.Redirect ||
                response?.StatusCode == HttpStatusCode.RedirectKeepVerb ||
                response?.StatusCode == HttpStatusCode.RedirectMethod)
            {
                // This should rarely happen if AllowAutoRedirect is enabled
                // Log as informational since HttpClient should have followed it
                _logger.LogInformation(
                    "Redirect response received (Status: {StatusCode}). Original: {OriginalUrl}, Final: {FinalUrl} [CorrelationId: {CorrelationId}]",
                    response.StatusCode,
                    LoggingUtility.SanitizeUrl(request.RequestUri?.ToString() ?? string.Empty),
                    LoggingUtility.SanitizeUrl(response.RequestMessage?.RequestUri?.ToString() ?? "unknown"),
                    httpSendResults.CorrelationId);
                
                // Don't treat as error - HttpClient handles redirects automatically
                httpSendResults.StatusCode = response.StatusCode;
            }

            // Step 6: Process the response
            var result = await ProcessHttpResponseAsync(response, httpSendResults, ct).ConfigureAwait(false);

            // Record the timing information
            stopwatch.Stop();
            result.ElapsedMilliseconds = stopwatch.ElapsedMilliseconds;
            result.CompletionDate = DateTime.UtcNow;

            return result;
        }
        catch (Exception ex)
        {
            // Stop the timer
            stopwatch.Stop();
            httpSendResults.ElapsedMilliseconds = stopwatch.ElapsedMilliseconds;
            httpSendResults.CompletionDate = DateTime.UtcNow;

            // Handle exception based on its type
            return await HandleExceptionAsync<T>(ex, httpSendResults, ct).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Handles exceptions that occur during HTTP requests in a standardized way.
    /// </summary>
    /// <typeparam name="T">The type of the expected response.</typeparam>
    /// <param name="exception">The exception that occurred.</param>
    /// <param name="httpSendResults">The HTTP request results object.</param>
    /// <param name="ct">The cancellation token.</param>
    /// <returns>An HTTP request result with appropriate error information.</returns>
    private Task<HttpRequestResult<T>> HandleExceptionAsync<T>(
    Exception exception,
    HttpRequestResult<T> httpSendResults,
    CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(exception);
        ArgumentNullException.ThrowIfNull(httpSendResults);

        // Get operation context for logging
        string operationName = $"HTTP {httpSendResults.RequestMethod.Method} {httpSendResults.SafeRequestPath}";

        // Process the exception to add context and record in error list
        Exception enrichedException = httpSendResults.ProcessException(exception, $"Error during {operationName}");

        // Set the appropriate status code based on the exception type
        httpSendResults.StatusCode = ErrorHandlingUtility.DetermineStatusCodeForException(exception);

        // Different handling based on exception type
        switch (exception)
        {
            case ArgumentNullException or ArgumentException:
                // Client-side validation error
                ErrorHandlingUtility.LogException(
                    enrichedException,
                    _logger,
                    operationName,
                    httpSendResults.CorrelationId);
                break;

            case HttpRequestException httpEx:
                // HTTP communication error
                _logger.Log(
                    httpEx.StatusCode.HasValue && (int)httpEx.StatusCode.Value < 500
                        ? LogLevel.Warning
                        : LogLevel.Error,
                    enrichedException,
                    "HTTP request failed with status {StatusCode}: {Message} [CorrelationId: {CorrelationId}]",
                    httpEx.StatusCode,
                    httpEx.Message,
                    httpSendResults.CorrelationId);
                break;

            case OperationCanceledException or TaskCanceledException:
                // Request was canceled
                _logger.LogWarning(
                    enrichedException,
                    "Request operation canceled [CorrelationId: {CorrelationId}]",
                    httpSendResults.CorrelationId);
                break;

            default:
                // Unexpected error
                _logger.LogError(
                    enrichedException,
                    "Unexpected error during {Operation}: {Message} [CorrelationId: {CorrelationId}]",
                    operationName,
                    enrichedException.Message,
                    httpSendResults.CorrelationId);
                break;
        }

        // Return a completed task with the modified httpSendResults
        return Task.FromResult(httpSendResults);
    }

    /// <summary>
    /// Releases resources owned by this service and writes any pending cURL command records.
    /// The injected <see cref="HttpClient"/> is not disposed; its lifetime belongs to the caller
    /// or to <see cref="IHttpClientFactory"/>.
    /// </summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Asynchronously releases resources owned by this service and writes any pending cURL command
    /// records without blocking. The DI container calls this when an async scope is disposed.
    /// The injected <see cref="HttpClient"/> is not disposed.
    /// </summary>
    /// <returns>A task that completes when cleanup is finished.</returns>
    public async ValueTask DisposeAsync()
    {
        await DisposeAsyncCore().ConfigureAwait(false);
        Dispose(disposing: false);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases resources owned by this service.
    /// </summary>
    /// <param name="disposing">True when called from <see cref="Dispose()"/>; false from a finalizer or after async disposal.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed)
        {
            return;
        }

        if (disposing)
        {
            _curlCommandSaver.Dispose();
        }

        _disposed = true;
    }

    /// <summary>
    /// Performs the asynchronous cleanup for <see cref="DisposeAsync"/>. Derived classes overriding
    /// this should call the base implementation.
    /// </summary>
    /// <returns>A task that completes when cleanup is finished.</returns>
    protected virtual async ValueTask DisposeAsyncCore()
    {
        if (_disposed)
        {
            return;
        }

        await _curlCommandSaver.DisposeAsync().ConfigureAwait(false);
        _disposed = true;
    }
}

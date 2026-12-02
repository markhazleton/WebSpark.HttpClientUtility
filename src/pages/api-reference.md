---
layout: layouts/base.njk
title: API reference
description: The public classes and interfaces in WebSpark.HttpClientUtility.
permalink: /api-reference/
---

# API reference

The public types you work with, grouped by feature.

## Core interfaces

### IHttpRequestResultService

Main interface for making HTTP requests.

```csharp
public interface IHttpRequestResultService
{
    Task<HttpRequestResult<T>> HttpSendRequestResultAsync<T>(
        HttpRequestResult<T> httpSendResults,
        [CallerMemberName] string memberName = "",
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        CancellationToken ct = default);
}
```

The method is annotated `[RequiresUnreferencedCode]`: responses are read with reflection-based System.Text.Json. For trimmed and Native AOT apps, use the `JsonTypeInfo<T>` overload below.

### HttpRequestResultServiceJsonExtensions

```csharp
public static class HttpRequestResultServiceJsonExtensions
{
    // Reads (and caches) the response with source-generated metadata instead of reflection
    public static Task<HttpRequestResult<T>> HttpSendRequestResultAsync<T>(
        this IHttpRequestResultService service,
        HttpRequestResult<T> httpSendResults,
        JsonTypeInfo<T> responseTypeInfo,
        [CallerMemberName] string memberName = "",
        [CallerFilePath] string filePath = "",
        [CallerLineNumber] int lineNumber = 0,
        CancellationToken ct = default);
}
```

```csharp
[JsonSerializable(typeof(WeatherData))]
internal partial class AppJsonContext : JsonSerializerContext;

var result = await http.HttpSendRequestResultAsync(request, AppJsonContext.Default.WeatherData);
```

## Core classes

### HttpRequestResult&lt;T&gt;

Represents an HTTP request and, after it is sent, its outcome. Failures come back as values (`StatusCode`, `ErrorList`), not exceptions.

| Property | Type | Description |
|----------|------|-------------|
| `RequestPath` | `string` | The URL to send the request to |
| `RequestMethod` | `HttpMethod` | HTTP method (default GET) |
| `RequestBody` | `StringContent?` | Request body |
| `RequestHeaders` | `Dictionary<string, string>?` | Extra headers |
| `CorrelationId` | `string` | Sent as `X-Correlation-ID`; generated if not set |
| `CacheDurationMinutes` | `int` | Cache duration for GET and HEAD when caching is enabled (default 0 = not cached; each request opts in) |
| `AuthenticationProvider` | `IAuthenticationProvider?` | Applied on the wire, on every attempt |
| `IsDebugEnabled` | `bool` | Logs the request body at Debug level |
| `ResponseResults` | `T?` | Deserialized response |
| `StatusCode` | `HttpStatusCode` | HTTP status code |
| `IsSuccessStatusCode` | `bool` | True for 2xx |
| `ErrorList` | `List<string>` | Errors collected while sending or deserializing |
| `ElapsedMilliseconds` / `RequestDurationMilliseconds` | `long` | Request duration |
| `CompletionDate` | `DateTime?` | When the request completed (UTC) |
| `RequestContext` | `Dictionary<string, object>` | Diagnostics such as `CacheHit`, `CacheAge`, `RetryCount` (set only when a retry happened) |

## Service registration extensions

### ServiceCollectionExtensions

```csharp
public static class ServiceCollectionExtensions
{
    public const string HttpClientName = "WebSparkHttpClient";
    public const string ResiliencePipelineName = "WebSparkResilience";

    public static IServiceCollection AddHttpClientUtility(this IServiceCollection services);

    public static IServiceCollection AddHttpClientUtility(
        this IServiceCollection services,
        Action<HttpClientUtilityOptions> configure);

    // Also configures the library's HttpClient (add handlers, change the timeout, ...)
    public static IServiceCollection AddHttpClientUtility(
        this IServiceCollection services,
        Action<HttpClientUtilityOptions> configure,
        Action<IHttpClientBuilder>? configureClient);

    // Quick setups
    public static IServiceCollection AddHttpClientUtilityWithCaching(this IServiceCollection services);
    public static IServiceCollection AddHttpClientUtilityWithResilience(
        this IServiceCollection services, int maxRetries = 3, double retryDelaySeconds = 1);
    public static IServiceCollection AddHttpClientUtilityWithAllFeatures(this IServiceCollection services);
}
```

Registration is additive and idempotent: calling `AddHttpClientUtility` twice does not add a second resilience handler. The effective `HttpClientUtilityOptions` is registered as a singleton.

### HttpClientUtilityOptions

```csharp
public class HttpClientUtilityOptions
{
    public bool EnableCaching { get; set; } = false;      // HybridCache layer
    public bool EnableResilience { get; set; } = false;   // retry + circuit breaker handler
    public bool EnableTelemetry { get; set; } = true;     // timing and logging layer
    public bool UseNewtonsoftJson { get; set; } = false;  // IStringConverter implementation
    public bool EnableBatchExecution { get; set; } = false;
    public HttpRequestResultPollyOptions ResilienceOptions { get; set; }
}
```

### HttpRequestResultPollyOptions

Resilience settings (the type and configuration section keep this name for compatibility). Values from the `HttpRequestResultPollyOptions` configuration section are applied first; the `configure` callback wins.

```csharp
public class HttpRequestResultPollyOptions
{
    public int MaxRetryAttempts { get; set; }          // default 3; 0 disables retries
    public TimeSpan RetryDelay { get; set; }           // default 1s; exponential backoff with jitter
    public int CircuitBreakerThreshold { get; set; }   // default 5 failures in 30s; minimum 2
    public TimeSpan CircuitBreakerDuration { get; set; } // default 30s; minimum 500 ms
}
```

## Testing package

```csharp
// WebSpark.HttpClientUtility.Testing
public static IServiceCollection UseFakeHttpResponseHandler(
    this IServiceCollection services,
    FakeHttpResponseHandler handler,
    string clientName = ServiceCollectionExtensions.HttpClientName);
```

Replaces only the network handler of the library's `HttpClient`; resilience, authentication, caching and your handlers still run.

## Batch execution

### IBatchExecutionService

Main orchestrator interface for batch execution.

```csharp
public interface IBatchExecutionService
{
    Task<BatchExecutionResult> ExecuteAsync(
        BatchExecutionConfiguration configuration,
        IBatchExecutionResultSink? resultSink = null,
        IProgress<BatchProgress>? progress = null,
        CancellationToken ct = default);
}
```

### BatchExecutionConfiguration

```csharp
public sealed class BatchExecutionConfiguration
{
    public string? RunId { get; set; }
    public IReadOnlyList<BatchEnvironment> Environments { get; set; } = [];
    public IReadOnlyList<BatchUserContext> Users { get; set; } = [];
    public IReadOnlyList<BatchRequestDefinition> Requests { get; set; } = [];
    public int Iterations { get; set; } = 1;
    public int MaxConcurrency { get; set; } = 10;
}
```

### BatchExecutionResult

```csharp
public sealed class BatchExecutionResult
{
    public string RunId { get; set; } = string.Empty;
    public int TotalPlannedCount { get; set; }
    public int CompletedCount { get; set; }
    public bool WasCancelled { get; set; }
    public BatchExecutionStatistics Statistics { get; set; } = new();
    public IReadOnlyList<BatchExecutionItemResult> Results { get; set; } = [];
}
```

### BatchProgress

```csharp
public sealed class BatchProgress
{
    public string RunId { get; set; } = string.Empty;
    public int CompletedCount { get; set; }
    public int TotalPlannedCount { get; set; }
    public BatchExecutionStatistics StatisticsSnapshot { get; set; } = new();
}
```

### IBatchExecutionResultSink

```csharp
public interface IBatchExecutionResultSink
{
    Task OnResultAsync(BatchExecutionItemResult result, CancellationToken ct = default);
}
```

### ITemplateSubstitutionService

```csharp
public interface ITemplateSubstitutionService
{
    string Render(string template, BatchUserContext? userContext);
}
```

## Authentication

### IAuthenticationProvider

Interface for authentication providers.

```csharp
public interface IAuthenticationProvider
{
    Task ApplyAuthenticationAsync(HttpRequestMessage request);
}
```

### BearerTokenAuthenticationProvider

Bearer token authentication.

```csharp
public class BearerTokenAuthenticationProvider : IAuthenticationProvider
{
    public BearerTokenAuthenticationProvider(string token);
    public Task ApplyAuthenticationAsync(HttpRequestMessage request);
}
```

### BasicAuthenticationProvider

Basic authentication (username/password).

```csharp
public class BasicAuthenticationProvider : IAuthenticationProvider
{
    public BasicAuthenticationProvider(string username, string password);
    public Task ApplyAuthenticationAsync(HttpRequestMessage request);
}
```

### ApiKeyAuthenticationProvider

API key authentication.

```csharp
public class ApiKeyAuthenticationProvider : IAuthenticationProvider
{
    public ApiKeyAuthenticationProvider(string headerName, string apiKey);
    public Task ApplyAuthenticationAsync(HttpRequestMessage request);
}
```

## Web crawling

### CrawlerOptions

Configuration for web crawler.

```csharp
public class CrawlerOptions
{
    public string BaseUrl { get; set; }
    public int MaxDepth { get; set; } = 3;
    public int MaxPages { get; set; } = 100;
    public bool RespectRobotsTxt { get; set; } = true;
    public string UserAgent { get; set; } = "WebSparkCrawler/1.0";
    public TimeSpan DelayBetweenRequests { get; set; } = TimeSpan.FromMilliseconds(500);
}
```

### SiteCrawler

Web crawler implementation.

```csharp
public class SiteCrawler
{
    public SiteCrawler(
        CrawlerOptions options,
        IHttpRequestResultService httpService,
        ILogger<SiteCrawler> logger);

    public Task CrawlAsync(CancellationToken cancellationToken = default);
    
    public event EventHandler<PageCrawledEventArgs>? PageCrawled;
    public event EventHandler<CrawlProgressEventArgs>? CrawlProgress;
}
```

**Events:**
- `PageCrawled` - Fired after each page is crawled
- `CrawlProgress` - Fired periodically with progress updates

## Utilities

### QueryStringParametersList

Helper for building query strings.

```csharp
public class QueryStringParametersList : List<KeyValuePair<string, string>>
{
    public void Add(string key, string value);
    public string ToQueryString();
}
```

**Example:**
```csharp
var queryParams = new QueryStringParametersList
{
    { "page", "1" },
    { "pageSize", "50" }
};

var queryString = queryParams.ToQueryString(); // "?page=1&pageSize=50"
```

### HttpResponse

Response wrapper class.

```csharp
public class HttpResponse
{
    public HttpStatusCode StatusCode { get; set; }
    public string? Content { get; set; }
    public Dictionary<string, IEnumerable<string>>? Headers { get; set; }
    public bool IsSuccessStatusCode { get; set; }
}
```

## Testing

### MockHttpRequestResultService&lt;T&gt;

Mock service for unit testing.

```csharp
public class MockHttpRequestResultService<T> : IHttpRequestResultService
{
    public MockHttpRequestResultService(HttpResponseMessage response);
    public MockHttpRequestResultService(T responseData, HttpStatusCode statusCode = HttpStatusCode.OK);
    
    public Task<HttpRequestResult<T>> HttpSendRequestResultAsync<T>(
        HttpRequestResult<T> request,
        CancellationToken cancellationToken = default);
}
```

## Concurrent requests

### IConcurrentHttpService

Interface for concurrent request execution.

```csharp
public interface IConcurrentHttpService
{
    Task<IEnumerable<HttpRequestResult<T>>> ExecuteConcurrentRequestsAsync<T>(
        IEnumerable<HttpRequestResult<T>> requests,
        CancellationToken cancellationToken = default);
}
```

## OpenTelemetry integration

### OpenTelemetry extensions

```csharp
public static class OpenTelemetryExtensions
{
    public static IServiceCollection AddWebSparkOpenTelemetry(
        this IServiceCollection services,
        Action<TracerProviderBuilder>? configure = null);
}
```

## Common status codes

| Code | Enum | Description |
|------|------|-------------|
| 200 | `HttpStatusCode.OK` | Success |
| 201 | `HttpStatusCode.Created` | Resource created |
| 204 | `HttpStatusCode.NoContent` | Success with no content |
| 400 | `HttpStatusCode.BadRequest` | Invalid request |
| 401 | `HttpStatusCode.Unauthorized` | Authentication required |
| 403 | `HttpStatusCode.Forbidden` | Access denied |
| 404 | `HttpStatusCode.NotFound` | Resource not found |
| 500 | `HttpStatusCode.InternalServerError` | Server error |
| 503 | `HttpStatusCode.ServiceUnavailable` | Service unavailable |

## Framework targets

- .NET 10
- .NET 9
- .NET 8 (still targeted; Microsoft support ended November 2026)

## NuGet package

- **Package name**: `WebSpark.HttpClientUtility`
- **Current version**: {{ nuget.version }}
- **Downloads**: {{ nuget.displayDownloads }}

## Source code

View the complete source code and contribute on [GitHub](https://github.com/markhazleton/WebSpark.HttpClientUtility).

## Next steps

<div class="cta-buttons">
  <a href="{{ '/examples/' | url }}" class="button primary">See examples</a>
  <a href="{{ '/getting-started/' | url }}" class="button secondary">Get started</a>
</div>

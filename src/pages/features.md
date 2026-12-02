---
layout: layouts/base.njk
title: Features
description: What WebSpark.HttpClientUtility does, from one-line setup to resilience, caching, telemetry, batch runs and crawling.
permalink: /features/
---

# Features

Everything the library does, with the code to turn each feature on.

## Core features

### Simple service registration

One-line setup with fluent configuration:

```csharp
// Basic setup
services.AddHttpClientUtility();

// With caching
services.AddHttpClientUtilityWithCaching();

// All features enabled
services.AddHttpClientUtilityWithAllFeatures();

// Custom configuration
services.AddHttpClientUtility(options => {
    options.EnableCaching = true;
    options.EnableResilience = true;
    options.EnableTelemetry = true;
    options.ResilienceOptions.MaxRetryAttempts = 5;
    options.ResilienceOptions.RetryDelay = TimeSpan.FromSeconds(2);
});
```

### Resilience inside HttpClient

Retries and a circuit breaker run as a handler inside the library's `HttpClient` (Microsoft.Extensions.Http.Resilience), so every attempt sees the real response:

- **Automatic Retry**: transient failures (5xx, 408, 429, network errors) with exponential backoff and jitter
- **Circuit Breaker**: opens when every request in a 30-second window fails; shared by the whole app, not reset per web request
- **Retry count on the result**: `RequestContext["RetryCount"]` when a retry happened
- **Bring your own**: leave `EnableResilience` off and add any handler, for example `AddStandardResilienceHandler()`, through `configureClient`

Configuration options:
- `MaxRetryAttempts` (default: 3; 0 disables retries)
- `RetryDelay` (default: 1 second; base of the exponential backoff)
- `CircuitBreakerThreshold` (default: 5 failures in 30 seconds; minimum 2)
- `CircuitBreakerDuration` (default: 30 seconds; minimum 500 ms)

### Response caching

Caching with a duration you set per request:

```csharp
var request = new HttpRequestResult<WeatherData>
{
    RequestPath = "https://api.example.com/weather",
    CacheDurationMinutes = 10 // Cache for 10 minutes
};

var result = await _httpService.HttpSendRequestResultAsync(request);
```

Features:
- **Per-Request Configuration**: Set cache duration per request
- **HybridCache**: in-memory, plus a distributed second tier when an `IDistributedCache` is registered
- **Successful responses only**: failures are returned, never cached
- **One call for many callers**: concurrent misses for the same key share one backend call
- **Private copies**: every caller gets its own result, so one caller's changes never reach another
- **Safe keys**: method, URL, authentication provider, headers (never `Authorization`) and response type

### Telemetry and observability

OpenTelemetry integration with metrics and tracing:

```csharp
services.AddWebSparkOpenTelemetry(tracerBuilder => {
    tracerBuilder
        .AddOtlpExporter()
        .AddConsoleExporter();
});
```

Features:
- **Request Tracing**: Track request duration and status
- **Correlation IDs**: Auto-generated for distributed tracing
- **Metrics**: Success rate, response time, error counts
- **OTLP Support**: Modern OpenTelemetry Protocol integration

### Batch execution orchestration

Execute environment x user x request combinations with progress and aggregate statistics:

```csharp
services.AddHttpClientUtility(options =>
{
    options.EnableBatchExecution = true;
    options.EnableResilience = true;
});

var result = await batchExecutionService.ExecuteAsync(configuration, resultSink, progress, cancellationToken);
```

Features:
- **Combinatorial Expansion**: Runs all environment, user, request, and iteration combinations
- **Template Substitution**: Applies `{key}` and `{{encoded_user_name}}` tokens for per-user requests
- **Concurrency Control**: Semaphore-based max in-flight request throttling
- **Progress Updates**: Optional `IProgress<BatchProgress>` callback with running snapshots
- **Streaming Results**: Optional `IBatchExecutionResultSink` receives per-item outcomes as they complete
- **Statistics & Percentiles**: Total/success/failure plus P50, P95, and P99 timings

### Web crawling

A web crawler that respects robots.txt:

```csharp
var options = new CrawlerOptions
{
    BaseUrl = "https://example.com",
    MaxDepth = 3,
    MaxPages = 100,
    RespectRobotsTxt = true,
    UserAgent = "MyBot/1.0"
};

var crawler = new SiteCrawler(options, httpService, logger);
await crawler.CrawlAsync(cancellationToken);
```

Features:
- **Robots.txt Parsing**: Automatic compliance with robots.txt rules
- **Depth Control**: Limit crawl depth to prevent infinite loops
- **Rate Limiting**: Configurable delay between requests
- **SignalR Integration**: Real-time progress updates
- **Concurrent Crawling**: Parallel page processing

### Authentication

Multiple authentication providers built-in:

```csharp
// Bearer Token
var bearerAuth = new BearerTokenAuthenticationProvider("your-token", loggerFactory.CreateLogger<BearerTokenAuthenticationProvider>());

// Basic Auth
var basicAuth = new BasicAuthenticationProvider("username", "password", loggerFactory.CreateLogger<BasicAuthenticationProvider>());

// API Key
var apiKeyAuth = new ApiKeyAuthenticationProvider("your-key", "X-API-Key", loggerFactory.CreateLogger<ApiKeyAuthenticationProvider>());

var request = new HttpRequestResult<Data>
{
    RequestPath = "https://api.example.com/data",
    AuthenticationProvider = bearerAuth
};
```

### Testing support

Mock service for unit testing:

```csharp
var mockResponse = new HttpResponseMessage(HttpStatusCode.OK)
{
    Content = new StringContent("{\"id\":1}", Encoding.UTF8, "application/json")
};

var mockService = new MockHttpRequestResultService<Data>(mockResponse);
var result = await mockService.HttpSendRequestResultAsync(request);

Assert.IsTrue(result.IsSuccessStatusCode);
```

### Advanced features

#### Object pooling
Efficient memory management with object pool pattern for high-throughput scenarios.

#### Fire-and-forget requests
Background HTTP requests without waiting for responses.

#### Concurrent requests
Execute multiple HTTP requests in parallel with automatic result aggregation.

#### Request and response streaming
Support for streaming large files and real-time data.

#### cURL command generation
Save requests as cURL commands for debugging and sharing.

## Pipeline architecture

1. **Telemetry** (`HttpRequestResultServiceTelemetry`): optional, outermost, measures everything inside it
2. **Cache** (`HttpRequestResultServiceCache`): optional, HybridCache around the typed result
3. **Base service** (`HttpRequestResultService`): builds the request, sends it, deserializes the response
4. **Resilience handler**: optional retry and circuit breaker inside `HttpClient`
5. **AuthenticationHandler**: applies the request's authentication provider on every attempt
6. **Your handlers**: added with `AddHttpClientUtility(options, client => client.AddHttpMessageHandler<...>())`

This design allows you to:
- Enable only the features you need
- Add your own handlers to the same `HttpClient`
- Test behavior through a real `HttpClient` with only the network faked (`UseFakeHttpResponseHandler` in the Testing package)
- Use `JsonTypeInfo<T>` overloads for trimmed and Native AOT apps

## Framework support

- .NET 10
- .NET 9
- .NET 8 (still targeted; Microsoft support ended November 2026)

## Production ready

- **Automated tests**: the full suite runs on .NET 8, .NET 9 and .NET 10
- **Strong naming**: the assembly is signed
- **Nullable reference types**: full nullability annotations
- **Code analysis**: warning level 5 with .NET analyzers enabled
- **Multi-targeting**: .NET 8, .NET 9 and .NET 10

## Next steps

<div class="cta-buttons">
  <a href="{{ '/getting-started/' | url }}" class="button primary">Get started</a>
  <a href="{{ '/examples/' | url }}" class="button secondary">See examples</a>
</div>

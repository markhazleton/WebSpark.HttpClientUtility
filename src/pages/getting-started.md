---
layout: layouts/base.njk
title: Getting started
description: From install to your first request with WebSpark.HttpClientUtility.
permalink: /getting-started/
---

# Getting started

Install the package, register it in one line, and send your first request.

## Installation

Install via NuGet Package Manager:

```powershell
dotnet add package WebSpark.HttpClientUtility
```

Or via Package Manager Console:

```powershell
Install-Package WebSpark.HttpClientUtility
```

## Basic setup

### Step 1: Register services

In your `Program.cs` or `Startup.cs`:

```csharp
using WebSpark.HttpClientUtility;

var builder = WebApplication.CreateBuilder(args);

// Basic registration
builder.Services.AddHttpClientUtility();

var app = builder.Build();
```

### Step 2: Inject and use

```csharp
using WebSpark.HttpClientUtility.RequestResult;

public class WeatherService
{
    private readonly IHttpRequestResultService _httpService;

    public WeatherService(IHttpRequestResultService httpService)
    {
        _httpService = httpService;
    }

    public async Task<WeatherData?> GetWeatherAsync(string city)
    {
        var request = new HttpRequestResult<WeatherData>
        {
            RequestPath = $"https://api.weather.com/v1/current/{city}",
            RequestMethod = HttpMethod.Get
        };

        var result = await _httpService.HttpSendRequestResultAsync(request);

        if (result.IsSuccessStatusCode)
        {
            return result.ResponseResults;
        }

        return null;
    }
}
```

## Enable optional features

### Caching

```csharp
builder.Services.AddHttpClientUtility(options => {
    options.EnableCaching = true;
});
```

Use caching in requests:

```csharp
var request = new HttpRequestResult<WeatherData>
{
    RequestPath = "https://api.weather.com/v1/current/seattle",
    RequestMethod = HttpMethod.Get,
    CacheDurationMinutes = 15 // Cache for 15 minutes
};
```

### Resilience (retry and circuit breaker)

```csharp
builder.Services.AddHttpClientUtility(options => {
    options.EnableResilience = true;
    options.ResilienceOptions.MaxRetryAttempts = 3;
    options.ResilienceOptions.RetryDelay = TimeSpan.FromSeconds(1);
});
```

### Telemetry

```csharp
using WebSpark.HttpClientUtility.OpenTelemetry;

builder.Services.AddHttpClientUtility(options => {
    options.EnableTelemetry = true;
});

builder.Services.AddWebSparkOpenTelemetry(tracerBuilder => {
    tracerBuilder.AddOtlpExporter();
});
```

### Batch execution orchestration

```csharp
using WebSpark.HttpClientUtility.BatchExecution;

builder.Services.AddHttpClientUtility(options => {
    options.EnableBatchExecution = true;
    options.EnableResilience = true;
});

var batchService = serviceProvider.GetRequiredService<IBatchExecutionService>();

var config = new BatchExecutionConfiguration
{
    Environments =
    [
        new BatchEnvironment { Name = "Local", BaseUrl = "https://localhost:5001" }
    ],
    Users =
    [
        new BatchUserContext
        {
            UserId = "john.doe",
            Properties = new Dictionary<string, string> { ["userId"] = "42" }
        }
    ],
    Requests =
    [
        new BatchRequestDefinition
        {
            Name = "GetProfile",
            Method = "GET",
            PathTemplate = "/api/users/{userId}"
        }
    ],
    Iterations = 1,
    MaxConcurrency = 4
};

var result = await batchService.ExecuteAsync(config);
Console.WriteLine($"Completed: {result.CompletedCount}/{result.TotalPlannedCount}");
```

### All features enabled

Quick setup with everything enabled:

```csharp
builder.Services.AddHttpClientUtilityWithAllFeatures();
```

## Working with requests

### POST request with JSON

```csharp
var request = new HttpRequestResult<UserResponse>
{
    RequestPath = "https://api.example.com/users",
    RequestMethod = HttpMethod.Post,
    RequestBody = new { Name = "John Doe", Email = "john@example.com" }
};

var result = await _httpService.HttpSendRequestResultAsync(request);
```

### Adding headers

```csharp
var request = new HttpRequestResult<Data>
{
    RequestPath = "https://api.example.com/data",
    RequestMethod = HttpMethod.Get,
    RequestHeaders = new Dictionary<string, string>
    {
        { "Accept", "application/json" },
        { "X-Custom-Header", "value" }
    }
};
```

### Authentication

```csharp
using WebSpark.HttpClientUtility.Authentication;

var request = new HttpRequestResult<Data>
{
    RequestPath = "https://api.example.com/secure/data",
    RequestMethod = HttpMethod.Get,
    AuthenticationProvider = new BearerTokenAuthenticationProvider("your-token", loggerFactory.CreateLogger<BearerTokenAuthenticationProvider>())
};
```

## Handling responses

### Check status

```csharp
var result = await _httpService.HttpSendRequestResultAsync(request);

if (result.IsSuccessStatusCode)
{
    var data = result.ResponseResults;
    Console.WriteLine($"Success: {data}");
}
else
{
    Console.WriteLine($"Error {result.StatusCode}: {string.Join(", ", result.ErrorList)}");
}
```

### Access response details

```csharp
var result = await _httpService.HttpSendRequestResultAsync(request);

Console.WriteLine($"Status Code: {result.StatusCode}");
Console.WriteLine($"Duration: {result.RequestDurationMilliseconds}ms");
Console.WriteLine($"Correlation ID: {result.CorrelationId}");
Console.WriteLine($"Response Headers: {result.ResponseHeaders}");
```

## Configuration options

### Complete configuration example

```csharp
builder.Services.AddHttpClientUtility(options =>
{
    // Enable features
    options.EnableCaching = true;
    options.EnableResilience = true;
    options.EnableTelemetry = true;

    // Resilience settings
    options.ResilienceOptions.MaxRetryAttempts = 5;
    options.ResilienceOptions.RetryDelay = TimeSpan.FromSeconds(2);
    options.ResilienceOptions.CircuitBreakerThreshold = 10;
    options.ResilienceOptions.CircuitBreakerDuration = TimeSpan.FromMinutes(1);

    // Cache settings are per-request via CacheDurationMinutes
});
```

## Testing your code

Use the mock service for unit tests:

```csharp
using WebSpark.HttpClientUtility.MockService;

[TestMethod]
public async Task TestWeatherService()
{
    // Arrange
    var mockResponse = new HttpResponseMessage(HttpStatusCode.OK)
    {
        Content = new StringContent(
            "{\"temperature\":72,\"condition\":\"Sunny\"}",
            Encoding.UTF8,
            "application/json"
        )
    };

    var mockService = new MockHttpRequestResultService<WeatherData>(mockResponse);
    var weatherService = new WeatherService(mockService);

    // Act
    var weather = await weatherService.GetWeatherAsync("seattle");

    // Assert
    Assert.IsNotNull(weather);
    Assert.AreEqual(72, weather.Temperature);
}
```

## Common patterns

### Retry failed requests automatically

Resilience is enabled - just make the request:

```csharp
// Will automatically retry on transient failures
var result = await _httpService.HttpSendRequestResultAsync(request);
```

### Cache API responses

```csharp
// First call hits the API
var result1 = await _httpService.HttpSendRequestResultAsync(request);

// Second call within cache duration returns cached data
var result2 = await _httpService.HttpSendRequestResultAsync(request);
```

### Track request performance

```csharp
var result = await _httpService.HttpSendRequestResultAsync(request);
Console.WriteLine($"Request took {result.RequestDurationMilliseconds}ms");
```

### Track batch progress

```csharp
var progress = new Progress<BatchProgress>(update =>
{
    Console.WriteLine($"{update.CompletedCount}/{update.TotalPlannedCount}");
});

var result = await batchService.ExecuteAsync(config, resultSink: null, progress: progress);
Console.WriteLine($"P95: {result.Statistics.P95Milliseconds}ms");
```

## Next steps

<div class="cta-buttons">
  <a href="{{ '/features/' | url }}" class="button primary">See every feature</a>
  <a href="{{ '/examples/' | url }}" class="button secondary">See more examples</a>
  <a href="{{ '/api-reference/' | url }}" class="button secondary">API reference</a>
</div>

## Need help?

- [Read the README](https://github.com/markhazleton/WebSpark.HttpClientUtility)
- [Report an issue](https://github.com/markhazleton/WebSpark.HttpClientUtility/issues)
- [Ask a question](https://github.com/markhazleton/WebSpark.HttpClientUtility/discussions)

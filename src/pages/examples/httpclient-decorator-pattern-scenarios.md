---
layout: layouts/base.njk
title: Resilience and concurrency scenarios
description: Resilience and concurrency examples for the HttpClient pipeline.
permalink: /examples/httpclient-decorator-pattern-scenarios/
---

# Resilience and concurrency scenarios

Resilience and concurrency examples from the original decorator demo, updated for the current pipeline. Resilience now runs as a handler inside `HttpClient`, not as a decorator.

## Resilience configuration with seconds-based aliases

The package supports both TimeSpan-style settings and seconds-based aliases under `HttpRequestResultPollyOptions` (the section keeps its name).

```json
{
  "HttpRequestResultPollyOptions": {
    "MaxRetryAttempts": 3,
    "RetryDelaySeconds": 1,
    "CircuitBreakerThreshold": 5,
    "CircuitBreakerDurationSeconds": 30
  }
}
```

Equivalent TimeSpan form:

```json
{
  "HttpRequestResultPollyOptions": {
    "MaxRetryAttempts": 3,
    "RetryDelay": "00:00:01",
    "CircuitBreakerThreshold": 5,
    "CircuitBreakerDuration": "00:00:30"
  }
}
```

## Circuit breaker scenario

```csharp
builder.Services.AddHttpClientUtility(options =>
{
    options.EnableResilience = true;
    options.ResilienceOptions.MaxRetryAttempts = 3;
    options.ResilienceOptions.CircuitBreakerThreshold = 5;
    options.ResilienceOptions.CircuitBreakerDuration = TimeSpan.FromSeconds(30);
});

var result = await httpService.HttpSendRequestResultAsync(new HttpRequestResult<StatusPayload>
{
    RequestPath = "https://api.example.com/status",
    RequestMethod = HttpMethod.Get
});

if (!result.IsSuccessStatusCode)
{
    // Transient failures (5xx, 408, 429, network errors) were retried before this result came back
    result.RequestContext.TryGetValue("RetryCount", out var retries);
    logger.LogWarning("Request failed with {StatusCode} after {Retries} retries", result.StatusCode, retries ?? 0);
}
```

## Concurrent calls scenario

```csharp
using WebSpark.HttpClientUtility.Concurrent;

var requests = new List<HttpRequestResult<ApiResult>>
{
    new() { RequestPath = "https://api.example.com/a", RequestMethod = HttpMethod.Get },
    new() { RequestPath = "https://api.example.com/b", RequestMethod = HttpMethod.Get },
    new() { RequestPath = "https://api.example.com/c", RequestMethod = HttpMethod.Get }
};

var concurrent = serviceProvider.GetRequiredService<IConcurrentHttpRequestResultService>();
var responses = await concurrent.ProcessRequestListAsync(requests, maxConcurrentRequests: 3);
```

## Notes

- Pipeline order: telemetry -> cache -> base service -> resilience handler -> authentication -> your handlers.
- Prefer one-line DI registration (`AddHttpClientUtility`) and opt in to features through options.
- Test resilience settings through a real `HttpClient`: `UseFakeHttpResponseHandler` (Testing package) fakes only the network.
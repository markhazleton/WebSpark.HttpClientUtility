---
layout: layouts/base.njk
title: HttpClient decorator pattern scenarios
description: Resilience and concurrency examples for the decorator chain.
permalink: /examples/httpclient-decorator-pattern-scenarios/
---

# HttpClient decorator pattern scenarios

Resilience and concurrency examples from the original demo, updated for the current package API.

## Resilience configuration with seconds-based aliases

The current package supports both TimeSpan-style settings and legacy seconds-based aliases under `HttpRequestResultPollyOptions`.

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
    logger.LogWarning("Request failed with {StatusCode}; retries applied by Polly", result.StatusCode);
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

- Keep decorator order unchanged: base -> cache -> polly -> telemetry.
- Prefer one-line DI registration (`AddHttpClientUtility`) and opt in to features through options.
- Use automated tests when changing resilience settings to preserve compatibility.
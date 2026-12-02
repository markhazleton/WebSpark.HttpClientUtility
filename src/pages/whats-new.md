---
layout: layouts/base.njk
title: What's new in v3
description: What changed in WebSpark.HttpClientUtility v3, why it changed, and the .NET 10 HttpClient practices the library now follows.
permalink: /whats-new/
---

# What's new in v3

Version 3 rebuilds the library's HTTP pipeline on current .NET 10 guidance for `HttpClient`. Most code compiles unchanged: `HttpRequestResult<T>`, `IHttpRequestResultService` and the one-line `AddHttpClientUtility(...)` registration keep their shape. What changed is *where* each feature runs, and that change fixes five problems in 2.x.

## Why it changed

We tested 2.x the way a consumer uses it: register the library, send real requests through a real `HttpClient`, and fake only the network. Five tests failed, each for a reason that the existing unit tests had hidden by mocking the inner service.

| 2.x problem | What actually happened | v3 fix |
|---|---|---|
| Retries never ran | The Polly decorator wrapped a service that turns failures into values instead of throwing. With resilience "enabled", a 503 came straight back. | Retries run inside `HttpClient`, where the real status code is visible. |
| The circuit breaker never opened | The decorator chain was built per DI scope, so every web request got a new breaker. | One resilience pipeline per named client, shared by the whole app. |
| "Streaming" buffered everything | `SendAsync` read the whole body into memory before the streaming path ran, and responses were never disposed. | `HttpCompletionOption.ResponseHeadersRead`, stream deserialization, responses disposed. |
| Authentication providers were ignored | `AuthenticationProvider` was documented but never called; requests went out without credentials. | An authentication handler applies the provider on every attempt. |
| The cache shared one object across callers | Every cache hit returned the same mutable result, carrying the first caller's correlation ID; concurrent misses all hit the backend. | `HybridCache`: a private copy per caller and one backend call for concurrent misses. |

## How a request flows now

```text
IHttpRequestResultService
  Telemetry          result level, outermost: measures cache hits and retries too
  Cache              result level, HybridCache: a hit never touches the network
  Base service       builds the request, sends it, deserializes the response
    HttpClient "WebSparkHttpClient" (IHttpClientFactory)
      Resilience          retry + circuit breaker, sees every attempt
      Authentication      applied on every attempt, so a retry uses a refreshed token
      Your handlers       added through AddHttpClientUtility(options, client => ...)
      Network
```

The rule behind it: **result-level concerns wrap the service; transport concerns are handlers inside `HttpClient`.** A retry has to see real responses, so it belongs in the handler pipeline, not around a service that has already turned a failure into a value.

## .NET 10 practices the library now follows

| Practice | What v3 does | Why |
|---|---|---|
| Compose with `IHttpClientFactory` handlers | One named client with `DelegatingHandler`s; registration is additive and idempotent, and `AddHttpClientUtility(options, configureClient)` exposes the `IHttpClientBuilder`. | Handlers see every attempt and compose with yours. Replacing a registration silently drops someone else's features. ([IHttpClientFactory](https://learn.microsoft.com/dotnet/core/extensions/httpclient-factory)) |
| Use `Microsoft.Extensions.Http.Resilience` | Retry (exponential backoff with jitter; 5xx, 408, 429 and network errors) and a ratio-based circuit breaker. `RequestContext["RetryCount"]` reports retries. | The supported way to add Polly v8 strategies to `HttpClient`; pipelines are shared per client. ([HTTP resilience](https://learn.microsoft.com/dotnet/core/resilience/http-resilience)) |
| Cache with `HybridCache` | Only 2xx responses to GET and HEAD are cached, each caller gets a copy, concurrent misses share one call, and an `IDistributedCache` becomes a second tier. | Stampede protection and a distributed tier without custom code. ([HybridCache](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid)) |
| Read responses as streams | `ResponseHeadersRead`, deserialize from the stream above `HttpClient:StreamingThreshold` (default 10 MB, now actually applied), dispose every response. | Large bodies are not held in memory; connections return to the pool. |
| Reuse `JsonSerializerOptions` | One static options instance for responses. | System.Text.Json caches metadata per options instance (analyzer CA1869). |
| Source-generated JSON for trimming and AOT | `HttpSendRequestResultAsync(request, AppJsonContext.Default.MyType)` reads *and caches* without reflection; curl capture uses a source-generated context. | Reflection-based serialization fails in trimmed apps. We removed a suppression that claimed otherwise. |
| Let the host own telemetry configuration | `AddWebSparkOpenTelemetry()` adds the library's sources and HttpClient instrumentation but no longer sets `service.name`. Activity sources are static. | The resource describes the application, not a library. .NET 8+ also emits `System.Net.Http` metrics, and .NET 9+ emits HTTP activities, which your exporters pick up. ([Networking telemetry](https://learn.microsoft.com/dotnet/fundamentals/networking/telemetry/tracing)) |
| Send honest headers | User-Agent `WebSpark.HttpClientUtility/{version}` instead of a 2017 Chrome string; no forced `Accept-Language`. | Servers block spoofed agents; content negotiation is the caller's choice. |
| Test through a real `HttpClient` | Behavior tests replace only the primary handler. The Testing package gives you the same with `services.UseFakeHttpResponseHandler(fake)`. | A test that mocks the behavior it claims to check is not evidence; that is how the 2.x retry bug shipped. |
| Keep the build honest | Central package management on the .NET 10 line, warnings as errors, package validation against the last release. | Every intended break is recorded; anything else fails the build. |

## Upgrading from 2.x

| Change | What to do |
|---|---|
| `HttpRequestResultServicePolly` and the Polly dependency are removed. | Use `options.EnableResilience = true`. If you composed decorators by hand, call `AddHttpClientUtility` instead. |
| `HttpRequestResultServiceCache` takes `HybridCache` instead of `IMemoryCache`. | Use `options.EnableCaching = true`, or register `services.AddHybridCache()`. |
| Only successful responses to GET and HEAD are cached; the key includes the response type. | Nothing, unless you relied on cached failures or cached POST responses. |
| `CacheDurationMinutes` defaults to `0` (was `1`). | Set `CacheDurationMinutes` on each request you want cached. |
| `RequestContext` no longer has `MaxRetries`, `CircuitState`, `FinalCircuitState`. | `RetryCount` remains; read circuit state from resilience telemetry. |
| `CircuitBreakerThreshold` is failures in a 30-second window (minimum 2); `CircuitBreakerDuration` minimum is 500 ms. | Check very low thresholds or durations. |
| New default User-Agent; no `Accept-Language`. | Set them in `RequestHeaders` if an API needs them. |
| `AddWebSparkOpenTelemetry()` no longer sets `service.name`. | `services.AddOpenTelemetry().ConfigureResource(r => r.AddService("my-app"))`. |

The full list is in the [CHANGELOG](https://github.com/markhazleton/WebSpark.HttpClientUtility/blob/main/CHANGELOG.md).

## What did not change

- **Failures as values.** `HttpRequestResult<T>` still reports failures through `StatusCode` and `ErrorList` instead of throwing.
- **One-line setup.** `AddHttpClientUtility()` and the presets still work; the client builder is now available as well.
- **.NET 8 support.** Microsoft support for .NET 8 ended in November 2026, but dropping a target framework breaks consumers, and the new dependencies still support it. The packages target .NET 8, 9 and 10.
- **Newtonsoft.Json** remains available through `UseNewtonsoftJson`.

<div class="cta-buttons">
  <a href="{{ '/getting-started/' | url }}" class="button primary">Get started</a>
  <a href="https://httpclientdecorator.makeboldspark.com/WhatsNew" class="button secondary">See it in the live demo</a>
</div>

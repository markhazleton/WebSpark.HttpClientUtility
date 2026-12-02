---
id: architecture-http-pipeline
type: architecture
title: HTTP request pipeline
aliases:
  - request pipeline
  - decorator chain
  - resilience handler
  - HybridCache layer
appliesTo:
  - WebSpark.HttpClientUtility/ServiceCollectionExtensions.cs
  - WebSpark.HttpClientUtility/RequestResult/HttpRequestResultService.cs
  - WebSpark.HttpClientUtility/RequestResult/HttpRequestResultServiceCache.cs
  - WebSpark.HttpClientUtility/RequestResult/HttpRequestResultServiceTelemetry.cs
  - WebSpark.HttpClientUtility/RequestResult/HttpRequestResultServiceJsonExtensions.cs
  - WebSpark.HttpClientUtility/RequestResult/RetryTracking.cs
  - WebSpark.HttpClientUtility/Authentication/AuthenticationHandler.cs
  - WebSpark.HttpClientUtility/Streaming/StreamingHelper.cs
  - WebSpark.HttpClientUtility.Crawler/ServiceCollectionExtensions.cs
  - WebSpark.HttpClientUtility.Testing/FakeHttpClientServiceCollectionExtensions.cs
source_of_truth:
  - WebSpark.HttpClientUtility.Test/Pipeline/HttpPipelineBehaviorTests.cs
  - WebSpark.HttpClientUtility.Test/Pipeline/JsonTypeInfoPipelineTests.cs
  - WebSpark.HttpClientUtility.Test/Testing/FakeHttpResponseHandlerTests.cs
  - WebSpark.HttpClientUtility.Crawler.Test/CrawlerServiceCollectionExtensionsTests.cs
  - WebSpark.HttpClientUtility/ServiceCollectionExtensions.cs
links:
  references:
    - governance-constitution
---

# HTTP request pipeline

How a call to `IHttpRequestResultService.HttpSendRequestResultAsync` travels from the caller to
the network, and why each concern sits where it does. Constitution Principle VII (Pipeline
Composition Architecture) is the governing rule; this page describes how the code meets it.

## Shape

```text
IHttpRequestResultService                      (scoped)
  HttpRequestResultServiceTelemetry            result-level decorator, outermost
    HttpRequestResultServiceCache              result-level decorator, HybridCache
      HttpRequestResultService                 builds the request, sends, deserializes
        HttpClient "WebSparkHttpClient"        from IHttpClientFactory
          resilience handler "WebSparkResilience"   retry + circuit breaker
            AuthenticationHandler                   applies AuthenticationProvider
              handlers added by the application     configureClient callback
                primary handler (network)
```

`AddHttpClientUtility(configure, configureClient)` in `ServiceCollectionExtensions.cs` builds all
of it. The constants `ServiceCollectionExtensions.HttpClientName` and `ResiliencePipelineName` name
the client and the resilience pipeline.

## Two kinds of concern

**Result-level concerns wrap `IHttpRequestResultService`.** They work with the typed
`HttpRequestResult<T>`:

- Telemetry is outermost so it measures cache hits, retries and failures alike.
- The cache stores the typed result, so a hit skips the network and retries entirely.

**Transport concerns are `DelegatingHandler`s on the named client.** They must see every attempt
and every real `HttpResponseMessage`:

- Resilience retries transient failures (5xx, 408, 429, network errors) with exponential backoff
  and jitter, and runs a ratio-based circuit breaker. Pipelines live per client name in the factory,
  so the breaker is shared across DI scopes.
- Authentication runs inside resilience, so each retry applies the provider again (a refreshed
  token is used). The service passes the provider through `HttpRequestMessage.Options`
  (`AuthenticationHandler.ProviderOption`).

### Why resilience is not a decorator

`HttpRequestResultService` converts failures into values (`StatusCode`, `ErrorList`) instead of
throwing. A retry wrapped around it therefore never sees a failure to retry. A decorator built in a
scoped factory also gets a new circuit breaker per scope, so the breaker never reaches its
threshold. Both were observed in the earlier design; `HttpPipelineBehaviorTests` keeps them from
coming back.

## Registration rules

- **Additive.** Registration adds to the client builder; it never replaces another library's or the
  application's handlers. The `configureClient` callback receives the `IHttpClientBuilder`.
- **Idempotent.** A private marker service ensures the library's handlers are added once, even if
  `AddHttpClientUtility` is called twice. The first call's resilience options win.
- **Effective options are a service.** `HttpClientUtilityOptions` is registered as a singleton after
  configuration binding (`HttpRequestResultPollyOptions` section) and the callback, which runs last
  and wins.
- **Crawler.** `AddHttpClientCrawler` registers its own named client (`SiteCrawler`, redirects and
  cookies) with `AuthenticationHandler`, and a keyed `IHttpRequestResultService`. It never replaces
  the application's registration.

## Behavior worth knowing

| Concern | Behavior | Evidence |
|---|---|---|
| Retry count | `RequestContext["RetryCount"]` is set when at least one retry happened. The retry strategy's `OnRetry` counts on the request message; the service copies it onto the result (`RetryTracking`). | `Resilience_RetriesExhausted_ReportsRetryCountOnTheFailedResult` |
| Caching | A request is cached only if it sets `CacheDurationMinutes` (default 0). Only GET and HEAD requests are cached; other methods always go to the backend, because the key does not include the request body. Only 2xx results with a body are cached. Failures are thrown out of the HybridCache factory (exceptions are never cached) and copied onto each waiting caller's result. Each caller gets its own result object and payload copy. Concurrent misses share one backend call. | `Caching_CallerMutatingResult_DoesNotAffectOtherCallers`, `Caching_ConcurrentMisses_MakeOneBackendCall`, `Caching_PostsWithDifferentBodies_BothReachTheBackend`, `Caching_UnsafeMethod_IsNeverCached`, `Caching_RequestWithoutCacheDuration_IsNotCached` |
| Cache key | Method, URL, authentication provider name, non-`Authorization` headers, response type; plus a marker when the entry is stored with caller-supplied JSON metadata. | `HttpRequestResultServiceCacheTests` |
| Streaming | Requests are sent with `ResponseHeadersRead` and responses are disposed. Bodies with a Content-Length above `HttpClient:StreamingThreshold` (default 10 MB) are deserialized from the network stream. | `Streaming_ResponseOverThreshold_IsStreamedAndDisposedNotBuffered`, `Streaming_ThresholdNotConfigured_SmallResponseIsBuffered` |
| Headers | User-Agent `WebSpark.HttpClientUtility/{version}`; `Accept: application/json` only if absent; no `Accept-Language`; `X-Correlation-ID` once per logical request (retries resend the same message). | `CreateHttpRequest_AddsDefaultHeadersAndCorrelationId` |
| OpenTelemetry | `AddWebSparkOpenTelemetry` adds the library's activity sources and HttpClient instrumentation. It does not set the resource; `service.name` belongs to the host. Activity sources are static. | `AddWebSparkOpenTelemetry_HostSetsServiceName_LibraryDoesNotOverrideIt` |

## Trimming and Native AOT

The interface method is annotated `[RequiresUnreferencedCode]` because responses are read with
reflection-based System.Text.Json. `HttpRequestResultServiceJsonExtensions` adds an overload taking
`JsonTypeInfo<T>`; the metadata travels on the request (internal `ResponseTypeInfo`) through the
decorators:

- `HttpRequestResultService` deserializes with it (`StreamingHelper`'s `JsonTypeInfo<T>` overload).
- The cache stores a `byte[]` written with it. HybridCache's default serializer for other types is
  reflection-based and also runs for the in-memory tier of mutable types, so caching the typed
  object would not be trim-safe.

A custom `IHttpRequestResultService` implementation does not see the metadata. The request body is
the caller's `HttpContent`. Curl capture serializes its records with a source-generated context.
Evidence: `JsonTypeInfoPipelineTests`, which use a type only a context-registered converter can read.

## Testing the pipeline

Behavior tests register the library as a consumer does and replace only the primary handler
(`ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(...))`). Mocking the inner
service is not evidence for transport behavior (Constitution Principle VIII). Consumers get the same
approach from the Testing package: `services.UseFakeHttpResponseHandler(fake)`.

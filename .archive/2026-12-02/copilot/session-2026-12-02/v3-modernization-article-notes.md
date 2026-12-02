# Article notes: modernizing an HttpClient library for .NET 10 (WebSpark.HttpClientUtility v3)

Working notes for an article. Each section records **what** changes and **why**, with the
evidence. Fill in the "After" lines as each deliverable lands, so the article can quote real
results instead of intentions.

## The story in one paragraph

WebSpark.HttpClientUtility wrapped `HttpClient` in a chain of service decorators: base → cache →
Polly → telemetry. That was a reasonable design before .NET 8. A dependency refresh and a review
against current Microsoft guidance showed that the design did more than look dated. It hid
defects: with resilience enabled, the library never retried a request, and the tests said it did.
The fix was not a patch to the decorators. The work moved cross-cutting HTTP behavior into the
place .NET now expects it, the `IHttpClientFactory` handler pipeline. That needed a constitution
amendment first, and it added a "genuine fixes" principle so the same kind of blind spot gets
caught next time.

## How it was found (process narrative)

1. **A routine dependency refresh turned up a trap.** Updating NuGet packages for .NET 10 found
   that OpenTelemetry 1.21.0 dropped its net8.0 and net9.0 builds. On those targets NuGet falls back
   to netstandard2.0, which depends on Microsoft.Extensions 11.0. That would quietly push .NET 11
   packages onto .NET 8 and 9 consumers. The fix was to hold OpenTelemetry at 1.20.x, put every
   version in `Directory.Packages.props`, and pin the SDK in `global.json`. Lesson: "latest version"
   and "latest version that still supports all my targets" are different questions. The nuspec
   dependency groups give the answer; `dotnet list package --outdated` does not.
2. **A guidance review found the structural problem.** Comparing the library with the .NET 10 and
   11 HttpClient guidance turned up five defects and about ten outdated patterns (listed below).
3. **The architecture rule had to change before the code could.** The project constitution
   *mandated* the decorator chain, so the first step was a governance change: a Constitution
   Amendment Proposal (CAP-2026-001) that took the constitution from 1.2.0 to 2.0.0.

## The defects (the hook for the article)

### 1. Retries that never happen

- **What (2.x):** `HttpRequestResultServicePolly` wraps `HttpRequestResultService` and retries on
  `HttpRequestException` or a timeout. The inner service catches *every* exception and returns a
  result object. It also never treats a 5xx response as a failure.
- **Why it matters:** With `EnableResilience = true` there is never anything to retry, so
  production gets no retries and no circuit breaking. The unit tests passed because they mocked
  the inner service to throw, which the real inner service never does.
- **Why the design caused it:** Resilience was placed *outside* a layer that converts failures into
  values. Resilience belongs where it can see real responses and status codes, which is the
  handler pipeline.
- **v3:** `AddResilienceHandler("WebSparkResilience", ...)` from `Microsoft.Extensions.Http.Resilience`
  runs inside the HttpClient pipeline. It maps the existing `ResilienceOptions` onto a retry
  strategy (`HttpRetryStrategyOptions`: transient status codes and exceptions, exponential backoff
  with jitter) and a circuit breaker. We chose this over `AddStandardResilienceHandler()` so that
  existing settings keep their meaning; consumers who want the standard pipeline can add it through
  the exposed `IHttpClientBuilder`.
- **Evidence:** Before (2.x, measured 2026-12-02): `Resilience_TransientServiceUnavailable_IsRetriedThenSucceeds`
  fails because the stub returning 503 then 200 sees 1 call, not 2. With resilience "enabled", the
  503 comes straight back to the caller. After (v3, 2026-12-02): passes on net8.0, net9.0 and
  net10.0. The stub sees 2 calls and the caller gets 200 with the payload.

### 2. A circuit breaker that resets on every web request

- **What (2.x):** The decorator chain is built in an `AddScoped` factory, so each DI scope (each
  ASP.NET request) gets a new circuit breaker.
- **Why it matters:** The breaker can never reach its failure threshold, so it never opens.
- **v3:** Resilience pipelines are kept per client name and live as long as the factory.
- **Evidence:** Before (2.x): `Resilience_FailuresAcrossScopes_OpenTheSharedCircuit` fails. Four
  failing calls in four scopes all reach the wire; the breaker never opens. After (v3): passes.
  Only 2 of the 4 calls reach the wire; the circuit opens and short-circuits the rest.
- **Breaking detail worth a sentence:** Polly v8's breaker is ratio-based. `CircuitBreakerThreshold`
  now maps to `MinimumThroughput` with `FailureRatio = 1.0`, so the minimum is 2. The break duration
  minimum is 500 ms. Both are documented as breaking changes.

### 3. "Streaming" that buffers everything first

- **What (2.x):** `StreamingHelper` switches to stream-based deserialization above a size
  threshold. But `SendAsync` used the default `HttpCompletionOption.ResponseContentRead`, so the
  whole body was already in memory by then. The response was also never disposed.
- **Why it matters:** Large payloads cost full memory anyway, so the feature did nothing.
- **v3:** `ResponseHeadersRead`, responses disposed, and `JsonSerializer.DeserializeAsync` reading
  from the network stream.
- **Evidence:** Before (2.x): `Streaming_ResponseOverThreshold_IsStreamedAndDisposedNotBuffered`
  fails on `WasBuffered`. A probe `HttpContent` shows HttpClient copied the whole body into memory
  before the "streaming" path ran. After (v3): passes. `WasBuffered` is false, `WasStreamed` is
  true and `WasDisposed` is true, so the body is read from the network stream and the response is
  released.

### 4. An authentication provider that is never called

- **What (2.x):** `HttpRequestResult<T>.AuthenticationProvider` is documented as the way to
  authenticate, but nothing calls it. Only the cache key uses it.
- **Why it matters:** Requests go out without credentials and nothing reports an error.
- **v3:** The service puts the provider on the request (`HttpRequestMessage.Options`), and an
  `AuthenticationHandler` (a `DelegatingHandler` added after the resilience handler, so it runs
  inside it) applies it on every attempt. A refreshed token is therefore used on retry.
- **Evidence:** Before (2.x): `Authentication_ProviderOnRequest_AddsItsHeaderOnTheWire` fails;
  no `Authorization` header reaches the wire. After (v3): passes. `Authorization: Bearer test-token`
  is on the wire.

### 5. A cache that shares one mutable object across callers

- **What (2.x):** The cache stores the `HttpRequestResult<T>` instance and returns that same object
  to every caller, then edits it on each hit (`RequestContext["CacheHit"]`). It also carries the
  first caller's correlation ID. Simultaneous cache misses all go to the backend (a stampede).
- **Why it matters:** Callers see each other's changes, correlation IDs point at the wrong request,
  and the backend gets load spikes on every cache miss.
- **v3:** `HybridCache` provides stampede protection and an optional distributed tier. Each caller
  gets its own result.
- **Evidence:** Before (2.x): `Caching_CallerMutatingResult_DoesNotAffectOtherCallers` fails;
  the second caller receives the *same object* the first caller changed.
  `Caching_ConcurrentMisses_MakeOneBackendCall` fails: five concurrent misses make five backend
  calls. After (v3): both pass. The second caller gets its own object with the original value and
  its own correlation ID; five concurrent misses make 1 backend call.
- **Behavior change to call out:** only successful (2xx) results with a body are cached. A failure
  is thrown out of the `HybridCache` factory (exceptions are never cached) and copied onto each
  waiting caller's own result. The cache key now also includes the response type.

## How the evidence was gathered

All six "before" results come from one test class, `HttpPipelineBehaviorTests`. It registers the
library exactly as a consumer does (`AddHttpClientUtility`) and swaps only the network handler, via
`ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(...))`. No inner service is
mocked. That is the point: the 2.x resilience tests mocked the inner service to throw, and so
"proved" retries that never happened. Run on 2.x (net10.0): 6 tests, 6 failures, each for the
predicted reason.

## The outdated patterns (the "modernize" half)

| Area | 2.x | v3 | Why (source) |
|---|---|---|---|
| Composition | Service decorators built by a hand-written DI factory (another registration once replaced it silently: audit finding ARCH1) | Handlers on `IHttpClientBuilder`; registrations add to each other | Factory guidance: handlers compose and consumers can extend them ([MS Learn: IHttpClientFactory](https://learn.microsoft.com/dotnet/core/extensions/httpclient-factory)) |
| Resilience | Polly v7-style `Policy` API, fixed delay | `AddResilienceHandler` (Polly v8 strategies), one pipeline per client name | [MS Learn: HTTP resilience](https://learn.microsoft.com/dotnet/core/resilience/http-resilience) |
| Caching | `IMemoryCache` decorator plus a key-tracking manager | `HybridCache` | [MS Learn: HybridCache](https://learn.microsoft.com/aspnet/core/performance/caching/hybrid); [GA announcement](https://devblogs.microsoft.com/dotnet/hybrid-cache-is-now-ga/) |
| JSON | New `JsonSerializerOptions` per response; deserialized from strings; reflection only | One reused options instance; stream deserialization; `JsonTypeInfo<T>` overloads | CA1869; trimming and AOT ([GetFromJsonAsync API](https://learn.microsoft.com/dotnet/api/system.net.http.json.httpclientjsonextensions.getfromjsonasync)) |
| Tracing | Custom `X-Correlation-ID` only; a new `ActivitySource` per scope | Static `ActivitySource`; built-in `System.Net.Http` activities (.NET 9+) and metrics (.NET 8+); W3C `traceparent` | [Networking tracing](https://learn.microsoft.com/dotnet/fundamentals/networking/telemetry/tracing), [System.Net metrics](https://learn.microsoft.com/dotnet/core/diagnostics/built-in-metrics-system-net) |
| OTel setup | Library sets `service.name` and a hard-coded "1.0.9" version | Library only publishes its source and meter names | A library must not configure the host's resource |
| Headers | Spoofed Chrome 58 (2017) User-Agent; forced `Accept-Language: en-US` | The library's own User-Agent; the caller chooses negotiation | Honesty; servers block spoofed agents |
| Request capture | Every body re-read as a string and rebuilt as `StringContent` | Body logged only at Debug level and never rebuilt | Multipart, stream and binary bodies broke |

## The governance angle (a section most articles skip)

- **The rule that protected the bug.** Constitution 1.x Principle VII required the decorator
  chain, including the position that made retries impossible. Code review alone could not fix
  this; the rule had to change first.
- **CAP-2026-001 → constitution 2.0.0.** Principle VII became "Pipeline Composition Architecture":
  transport concerns are handlers, result concerns wrap the service, and registration is additive.
  It also requires resilience tests to run through a real `HttpClient`. A transition clause keeps
  2.x valid until v3 merges.
- **Principle VIII, Genuine Fixes (intent over metrics).** A test that mocks out the behavior it
  claims to verify does not count as evidence. This turns the root cause of defect 1 into a
  reviewable rule.

## What did not change, and why

- `HttpRequestResult<T>` stays the main API: HTTP failures come back as values, not exceptions.
  Consumers rely on that.
- One-line registration (`AddHttpClientUtility(...)`) and the presets stay. The underlying
  `IHttpClientBuilder` is now available to consumers too.
- net8.0 stays a target. .NET 8 support ended on 2026-11-10, but dropping a target breaks
  consumers, and the new dependencies (Http.Resilience and Caching.Hybrid 10.11.1) still support it.
- .NET 11: little affects this library directly. Notable changes are HTTP/1.1 fallback for Windows
  auth, `InitialHttp2MaxConcurrentStreams`, and HTTP metrics moving to observable counters
  ([what's new](https://learn.microsoft.com/dotnet/core/whats-new/dotnet-11/libraries),
  [breaking changes](https://learn.microsoft.com/dotnet/core/compatibility/11)).

## Further reading collected during the work

- [.NET 10 networking improvements](https://devblogs.microsoft.com/dotnet/dotnet-10-networking-improvements/)
- [HttpClient resilience in .NET 10 (Dev Leader)](https://www.devleader.ca/2026/06/29/httpclient-resilience-in-net-10-timeout-retry-and-circuit-breaker-with-microsoftextensionshttpresilience)
- [HttpClient vs HttpClientFactory vs Refit in .NET 11 (Start Debugging)](https://startdebugging.net/2026/05/httpclient-vs-httpclientfactory-vs-refit/)
- [OpenTelemetry.Instrumentation.Http notes on .NET 9+ native instrumentation](https://www.nuget.org/packages/OpenTelemetry.Instrumentation.Http/1.16.0)

## Simplifications made during implementation (and why)

- **No separate correlation handler.** The service sets `X-Correlation-ID` once per logical
  request, and retries reuse that message, so every attempt already carries the same ID. A handler
  would add a moving part without changing behavior.
- **No separate curl-capture handler.** The 2.x defect was the body *rebuild*, not the capture's
  location. Removing the rebuild fixed it.
- **Registration is guarded.** Calling `AddHttpClientUtility` twice does not stack a second
  resilience pipeline (test: `Registration_CalledTwice_DoesNotStackResilienceHandlers`); the first
  call's resilience options win.
- **Consumers extend the client.** A new overload takes `Action<IHttpClientBuilder>`; a consumer
  handler runs on the library's client (test: `Registration_ConsumerHandler_RunsOnTheLibraryClient`).
- **`service.name` is the host's.** Test `AddWebSparkOpenTelemetry_HostSetsServiceName_LibraryDoesNotOverrideIt`
  fails when the old hard-coded `AddService("WebSpark.HttpClientUtility", "1.0.9")` is restored
  (mutation-checked) and passes without it.

## The test helpers had the same blind spot

- **What:** The Testing package's documented pattern was `new HttpClient(fakeHandler)`. That skips
  the library's pipeline completely, the same blind spot that let defect 1 ship. Worse, its
  `ThenOnNextRequest()` sequencing returned 503 then an *empty 200* instead of 503, 503, 200; it
  handed the same `HttpContent` to every response (so a second call after disposal threw
  `ObjectDisposedException`); and the project was not in the solution, so CI never built it (it did
  not even compile under the repo's warnings-as-errors rules).
- **Why it matters:** A consumer's "retry test" built with the fake could pass or fail for reasons
  unrelated to retries.
- **v3:** `services.UseFakeHttpResponseHandler(fake)` swaps only the network handler of the
  library's client. The fake copies content per response, answers sequences in order, is thread-safe,
  and is built and tested in CI.
- **Evidence:** Before (original fake, built with warnings relaxed so it would compile, 2026-12-02):
  `ThenOnNextRequest_ReturnsConfiguredResponsesInOrder_ThenRepeatsTheLast` fails at index 1 (200 for
  the second 503); `RespondWith_SameConfigurationUsedTwice_ReturnsReadableContentEachTime` throws
  `ObjectDisposedException`; `UseFakeHttpResponseHandler_RunsTheLibraryPipelineAgainstTheFake` gets an
  empty 200. After: all three pass on net8.0, net9.0 and net10.0.
- **Crawler:** the crawler's own client also ignored `AuthenticationProvider` (defect 4).
  `AddHttpClientCrawler_CrawlerClient_AppliesTheRequestAuthenticationProvider` failed (no
  `Authorization` on the wire) and passes once the crawler client adds `AuthenticationHandler`.

## The demo was teaching the old pattern (and some fiction)

- **What:** the demo pages are where most consumers copy code from. Several samples did not compile
  even against 2.x: a `RetryStrategy` property, an `EnableCircuitBreaker` flag and a `PollyOptions`
  appsettings section the library never read; authentication providers built without their required
  logger; a custom provider implementing a method the interface does not have. Two pages taught a
  hand-written `AddScoped<IHttpRequestResultService>` factory, which silently replaces the library's
  registration, the same trap behind audit finding ARCH1. The demo also never turned caching or
  resilience on, so its own Caching page never cached.
- **Why it matters:** documentation that cannot compile teaches people to stop trusting the docs.
  Documentation that compiles but replaces the pipeline is worse.
- **v3:** every sample uses `AddHttpClientUtility(options, configureClient)`. The Configuration page
  replaces "The decorator chain" with "The request pipeline": result-level decorators (telemetry,
  cache) outside, transport handlers (resilience, authentication, the application's own handlers)
  inside `HttpClient`, with a one-paragraph answer to "why not a retry decorator?".
- **Evidence:** smoke run 2026-12-02. All pages return 200; the failing-request demo returns 400 with
  0 retries (correct: a 400 is not transient); the repeat cached request took 3 ms against 155 ms.

## Keeping RetryCount

The 2.x decorator wrote `RetryCount` into `RequestContext`, and the docs taught reading it. Moving
retries into a handler would have dropped it silently. v3 keeps it: the retry strategy's `OnRetry`
counts on the `HttpRequestMessage` (retries resend the same message), and the service copies the
count onto the result. Tests: `Resilience_RetriesExhausted_ReportsRetryCountOnTheFailedResult`
(3 calls, `RetryCount` 2), `Resilience_FirstAttemptSucceeds_ReportsNoRetryCount`. Both fail with
`OnRetry` disabled (mutation-checked). `CircuitState` has no per-request equivalent and is
documented as removed.

## Trimming and AOT: JsonTypeInfo overloads, and a suppression that was not true

- **What:** every send method is `[RequiresUnreferencedCode]`, because responses are read with
  reflection-based System.Text.Json. v3 adds `service.HttpSendRequestResultAsync(request,
  AppJsonContext.Default.Weather)` as an **extension method**, so the interface (and every custom
  implementation) is unchanged.
- **Why an extension, not an interface method:** adding a member to `IHttpRequestResultService`
  breaks every implementation, including decorators that consumers wrote. The extension carries the
  metadata on the request object, so the library's decorators pass it through without changing.
- **The trap we hit:** making only deserialization trim-safe would have been a lie. Two other
  places on the path used reflection:
  1. **HybridCache.** Its default serializer for anything except `string` and `byte[]` is
     reflection-based System.Text.Json, and for mutable types it serializes even the in-memory tier
     (that is how each caller gets a copy). v3 caches a `byte[]` written with the caller's
     `JsonTypeInfo` when one is supplied.
  2. **`CurlCommandSaver`.** It had `[UnconditionalSuppressMessage]` with the justification "simple
     DTO, trim-safe". That is false: reflection serialization fails in a trimmed app however simple
     the type. It now uses a source-generated context, and the suppression is gone.
- **Evidence:** `JsonTypeInfoPipelineTests` use a type only a context-registered converter can read
  (no public state, no parameterless constructor). Buffered, streamed and cached reads pass.
  Mutation checks: with the service ignoring the type info, 3 of the 4 tests fail. With the cache
  forced onto HybridCache's default serializer, the cached read fails, and it fails *silently*: the
  second caller gets an object with its data lost, not an exception.
- **The one remaining suppression is narrow and tested:** the extension method calls the annotated
  interface method; its justification names the test class that proves the claim.

## A default that never applied

`HttpClient:StreamingThreshold` was read as `GetValue<long>(...) ?? 10 MB`. `GetValue<long>` returns
0 for a missing key, so `??` never fired: the documented 10 MB default never applied and every
response streamed. Test `Streaming_ThresholdNotConfigured_SmallResponseIsBuffered` failed before
the fix and passes after. The fix parses the value directly (`long.TryParse`, invariant culture),
which also removed another trimming suppression.

## Documentation as a test surface

Rewriting the docs against the real signatures found a second layer of drift, independent of v3:

- Samples using members that never existed: `ResponseContent`, `ResponseHeaders`, `RequestDuration`,
  `DefaultTimeout`, `ErrorDetails`, `Headers`.
- `new ApiKeyAuthenticationProvider("X-API-Key", "your-key")`: the arguments are the other way round
  (key first), and every provider needs a logger.
- The API reference said `EnableTelemetry` defaults to false (it is true) and implied
  `CacheDurationMinutes` defaults to 0 (it is 1, so with caching on, every request is cached for a
  minute unless it says otherwise).
- The README claimed `TreatWarningsAsErrors=false`; it is true.

Lesson for the article: samples are code that is never compiled. v3's docs were written from the
public signatures, and each pipeline claim in the new knowledge page names the test that proves it.

## Numbers

- Tests before this work: 268 / 268 / 273 (net8.0 / net9.0 / net10.0).
- After the core pipeline work: 273 / 273 / 278, after deleting the 4 Polly decorator tests that
  mocked the inner service.
- After the Crawler and Testing work: 276 / 276 / 281 main; crawler 43 / 43 / 43.
- After the demo and RetryCount work: 278 / 278 / 283 main; crawler 43 / 43 / 43.
- After JsonTypeInfo and the threshold fix: 283 / 283 / 288 main; crawler 43 / 43 / 43.

# Modernize WebSpark.HttpClientUtility for current .NET 10 HttpClient guidance (v3)

<!-- devspark_version: 9.7.0 -->

**Status**: Complete

## Intended outcome

A v3 of the packages built on current `IHttpClientFactory` guidance instead of the pre-.NET 8
service-decorator design, which also removes the defects that design hides:

- Registration builds on `IHttpClientBuilder`: consumers can configure the client, add their own
  handlers, and swap the primary handler. One-line registration still works.
- Cross-cutting behavior runs as `DelegatingHandler`s in the HttpClient pipeline: authentication
  (today `HttpRequestResult.AuthenticationProvider` is never applied), correlation ID, and curl
  capture (which today re-reads every body as a string and breaks non-text content).
- Resilience comes from `Microsoft.Extensions.Http.Resilience` (`AddStandardResilienceHandler`),
  one pipeline per client name. Today the Polly decorator never retries: the inner service catches
  every exception and does not fail on 5xx. Its circuit breaker is also per DI scope.
- Caching moves to `HybridCache`, which has stampede protection. Callers must no longer receive
  one shared, mutable cached `HttpRequestResult` instance.
- Responses use `HttpCompletionOption.ResponseHeadersRead` and are disposed, so large payloads
  really stream. `JsonSerializerOptions` is reused, and `JsonTypeInfo<T>` overloads support
  trimming and AOT.
- Telemetry uses a static `ActivitySource` and builds on the built-in `System.Net.Http` activities
  and metrics. The library no longer sets the host application's OpenTelemetry `service.name`.
- The default User-Agent is the library's own name and version (no spoofed browser string), and
  `Accept-Language` is no longer forced.

## Acceptance evidence

- `dotnet build` (TreatWarningsAsErrors) and `dotnet test` pass on net8.0, net9.0 and net10.0. The
  test count does not drop, except where tests are removed together with the code they cover.
- New tests drive a real `HttpClient` pipeline with a stub primary handler, not a mocked inner
  service, and prove all of the following:
  - a transient 503 is retried and then succeeds
  - circuit state is shared across DI scopes
  - the authentication provider's header reaches the wire
  - a response over the threshold is read as a stream, not buffered
  - concurrent cache misses make one backend call
  - one caller mutating a cached result does not affect other callers
- Package validation reports the expected breaking changes, and each one is listed in
  `CHANGELOG.md` under an Unreleased 3.0.0 section.
- The Crawler and Testing packages, the demo web app, README, `.github/copilot-instructions.md`,
  `.knowledge/`, and the docs site (`/src`) all describe and use the new API.

## Material exclusions

- Version bump, tag and NuGet publish (constitution VI: a separate release step).
- Dropping `net8.0` (see open decision below).
- A `net11.0` target, Refit or other generated clients, and new features beyond the findings above.

## Operating assumptions

Consumers are NuGet users on net8.0, net9.0 and net10.0 apps (ASP.NET Core and generic host).
The decision owner is the repository owner.

## Material decisions

- **Full v3 re-architecture, a MAJOR release.** Basis: developer decision in chat, 2026-12-02,
  choosing it over a non-breaking 2.x increment. The findings come from the codebase review in
  the same session.
- **Branch name** `005-work-modernize-for-net10` (corrected slug). Basis: developer decision.

## Invariants

- Domain invariant: `HttpRequestResult<T>` stays the primary consumer surface. HTTP failures come
  back as a result object, never as thrown exceptions.
- Architectural constraint: registration is still one line, with presets (constitution IV), and
  every request carries a correlation ID (constitution V).

## Unresolved blockers

- ~~Constitution amendment~~ **Resolved 2026-12-02**: constitution 2.0.0 applies CAP-2026-001.
  Principle VII is now "Pipeline Composition Architecture" (transport concerns as `IHttpClientBuilder`
  handlers, `Microsoft.Extensions.Http.Resilience`, additive registration, real-pipeline tests).
  Principle VIII "Genuine Fixes" was added. Basis: `.knowledge/governance/constitution.md` 2.0.0.
- **Open decision: Newtonsoft.Json.** Options are to keep it as a hard dependency, move it to an
  optional `WebSpark.HttpClientUtility.Newtonsoft` package, or drop it. The default is to keep it
  until the developer decides.
- **Open decision: drop net8.0 in this MAJOR?** The constitution allows it only in a MAJOR release
  and lists it as a follow-up. The default is to keep net8.0, because the request does not ask
  for it.

## Current implementation status

Branch created. Constitution amended to 2.0.0. No library code changed yet.

## Remaining Deliverables

Article capture applies to every deliverable: when one lands, fill in its "Evidence/After" lines and
any new WHAT/WHY in `.devspark.work/copilot/session-2026-12-02/v3-modernization-article-notes.md`
(developer request, 2026-12-02).

- [x] Real-pipeline characterization tests (a real `HttpClient` plus `FakeHttpResponseHandler`)
  reproduce the five 2.x defects and fail before any fix (constitution II, VII, VIII)
- [x] Pipeline foundation: `AddHttpClientUtility` registers the client through `IHttpClientBuilder`,
  exposes the builder, registers additively and keeps the presets (after: characterization tests)
- [x] Response handling: `ResponseHeadersRead` plus disposal, real streaming, one reused
  `JsonSerializerOptions`, `JsonTypeInfo<T>` overloads, the library's own User-Agent, no forced
  `Accept-Language` (after: pipeline foundation)
  - `JsonTypeInfo<T>`: **extension methods** (developer decision 2026-12-02):
    `HttpRequestResultServiceJsonExtensions.HttpSendRequestResultAsync(request, typeInfo)` plus a
    public `StreamingHelper.ProcessResponseAsync(..., JsonTypeInfo<T>, ...)` overload. The type info
    travels on an internal `HttpRequestResult<T>.ResponseTypeInfo`; the cache stores a `byte[]`
    written with it (HybridCache's default serializer for other types uses reflection).
  - `CurlCommandSaver` record serialization moved to a source-generated context (its old
    suppression claimed a reflection call was trim-safe).
  - `HttpClient:StreamingThreshold` fixed (developer decision): a missing, invalid or negative value
    now means the documented 10 MB default. Before, a missing key meant 0, so every response
    streamed. CHANGELOG: behavior fix.
- [x] Transport handlers: correlation ID outside resilience; authentication provider and curl
  capture inside it; non-text bodies captured without being rebuilt (after: pipeline foundation)
- [x] Resilience: `Microsoft.Extensions.Http.Resilience` 10.11.1 replaces
  `HttpRequestResultServicePolly` and the direct Polly reference. Map the existing
  `HttpRequestResultPollyOptions` settings where an equivalent exists; record the rest as breaking
  changes (after: transport handlers)
- [x] Caching: a `HybridCache` 10.11.1 decorator around `IHttpRequestResultService`, where each
  caller gets its own result and simultaneous misses make one backend call (after: pipeline
  foundation)
- [x] Telemetry: a static `ActivitySource`, `AddWebSparkOpenTelemetry` no longer sets
  `service.name`, and the library builds on `System.Net.Http` activities and metrics (after:
  pipeline foundation)
- [x] Crawler and Testing packages use the new registration; the crawler's keyed pipeline stays
  additive (after: resilience, caching)
  - Crawler client now carries `AuthenticationHandler` (defect 4 also applied to the crawler).
  - Testing: `UseFakeHttpResponseHandler` added; fake fixed (sequencing, per-response content copy,
    thread safety); project added to the solution, so CI now builds it (before, it did not compile
    under the repo's warnings-as-errors rules and was never built).
  - Left for the documentation deliverable: the Testing `.csproj` Description and Summary list
    `FakeMemoryCache`, fluent builders and xUnit fixtures, which do not exist; README-Testing's
    first two samples assign `ForRequest(...).RespondWith(...)` (a builder) to `fakeHandler` and
    pass it to `new HttpClient(...)`, which does not compile.
- [x] Demo web app: the Resilience, Caching, Authentication, Telemetry and Configuration pages and
  `JokeApiService` show v3 behavior (after: Crawler and Testing)
  - Demo `Program.cs` now turns on resilience and caching, so those pages demonstrate real behavior.
  - Pages had samples that did not compile even on 2.x (`RetryStrategy`, `EnableCircuitBreaker`, a
    `PollyOptions` section the library never read, provider constructors without loggers, a
    `GetAuthenticationHeadersAsync` method that does not exist). All now match the real API.
  - Telemetry and Authentication pages no longer show a hand-written `AddScoped<IHttpRequestResultService>`
    factory, which would replace the library's registration.
  - Smoke run (2026-12-02): all pages 200; RetryDemo returns 400 with `RetriesMade 0`; the repeat
    cached request took 3 ms against 155 ms for the first.
- [x] `RequestContext["RetryCount"]` kept in v3: the retry strategy's `OnRetry` counts on the request
  message and the service copies it to the result (present only when a retry happened). The 2.x
  `MaxRetries`, `CircuitState` and `FinalCircuitState` keys are gone: CHANGELOG breaking change.
- [x] Documentation: README, `/src` docs site, `.github/copilot-instructions.md` architecture
  section, a new `.knowledge/` node for the HTTP pipeline, `CHANGELOG.md` Unreleased 3.0.0 with the
  breaking changes, and package-validation suppressions that match those entries one for one
  (after: demo web app)
  - `.knowledge/architecture/http-pipeline.md` (type architecture; appliesTo the pipeline sources;
    source_of_truth cites the behavior tests). `build_knowledge_index.py --check` passes; the node is
    indexed with a `references` edge to the constitution.
  - CHANGELOG Breaking lists exactly the two API breaks in `CompatibilitySuppressions.xml`
    (CP0001 `HttpRequestResultServicePolly`, CP0002 cache constructor), each marked.
  - Package metadata (Title/Summary/Description/Tags) updated for base and Testing packages.
    `PackageReleaseNotes` and version strings left for the release step (no version bump here).
  - Docs samples corrected where they did not compile: `ResponseContent`, `RequestDuration`,
    `DefaultTimeout`, `ErrorDetails`, `Headers`, provider constructors without loggers, and
    `ApiKeyAuthenticationProvider` arguments in the wrong order; crawler sample return type.
  - `docs/` (tracked 11ty output) regenerated; line-ending-only asset changes reverted.
- [x] Verification: build and test on net8.0, net9.0 and net10.0 with warnings as errors; test
  count does not drop; the characterization tests pass; package validation lists only the
  documented breaks (after: documentation)
- [x] Newtonsoft.Json disposition: **keep** (developer decision 2026-12-02). No change; documentation
  keeps `UseNewtonsoftJson`.
  - 2026-12-02, Release: solution build 0 warnings / 0 errors (warnings as errors); tests 283 / 283 /
    288 main and 43 / 43 / 43 crawler on net8.0 / net9.0 / net10.0 (start of work: 268 / 268 / 273);
    behavior tests pass, each shown failing on the old code first; `dotnet pack` with package
    validation passes for the base and Testing packages, and the suppressions list only the two
    documented breaks.

## Found during implementation (not changed; developer decision)

- `HttpRequestResultBase.Retries` (default 3) is copied around but nothing acts on it. Retries are
  configured with `ResilienceOptions`. Candidate for `[Obsolete]` in v3.
- `HttpRequestResultPollyOptions` keeps its name (renaming is a break). Candidate for a v3 rename
  with the old name kept as an obsolete alias.

## Next useful action

All deliverables complete. Next: `/devspark-create-pr` (or `/devspark-closeout`). Test count now
283 / 283 / 288 main, 43 / 43 / 43 crawler (net8.0 / net9.0 / net10.0).

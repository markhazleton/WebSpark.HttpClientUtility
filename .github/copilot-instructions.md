# WebSpark.HttpClientUtility - AI Coding Agent Instructions

## Project Overview

This is a production-ready **NuGet library** that provides a comprehensive HttpClient wrapper with resilience, caching, telemetry, and web crawling capabilities. Target frameworks: `net8.0`, `net9.0`, and `net10.0` (.NET 10 LTS, supported until Nov 2028). .NET 8 reached end of support on 2026-11-10 but stays a target until the next MAJOR release, because dropping a target framework is a breaking change.

**Core Purpose**: Eliminate boilerplate HTTP code while providing enterprise-grade features through simple, fluent dependency injection.

## Constitution Authority

The project constitution at `.knowledge/governance/constitution.md` is the authoritative governance source for this repository.

- If any guidance in this file conflicts with the constitution, follow the constitution.
- Treat all architecture, process, and quality constraints as constitution-first.

## Architecture: Pipeline Composition

Read `.knowledge/architecture/http-pipeline.md` before changing request handling. In short:

```text
IHttpRequestResultService:  Telemetry -> Cache (HybridCache) -> HttpRequestResultService
HttpClient "WebSparkHttpClient":  Resilience -> AuthenticationHandler -> app handlers -> network
```

- **Result-level concerns** (telemetry, caching, deserialization) wrap or live in `IHttpRequestResultService`.
- **Transport concerns** (retry, circuit breaker, authentication, anything per attempt) are `DelegatingHandler`s added to the `IHttpClientBuilder` in `AddHttpClientUtility`. Never add a decorator for a transport concern: the base service turns failures into values, so a decorator cannot see them.
- **Registration is additive and idempotent.** Never replace or remove another registration of `IHttpRequestResultService`; the crawler uses a keyed service for its own pipeline.
- **Behavior tests go through a real `HttpClient`**: register the library as a consumer does and replace only the primary handler (see `WebSpark.HttpClientUtility.Test/Pipeline/`). A mocked inner service is not evidence for transport behavior (constitution Principle VIII).

## Project Structure

- `WebSpark.HttpClientUtility/` - Main library (publishable NuGet package)
    - `ServiceCollectionExtensions.cs` - **Entry point**: All DI registration happens here
    - `RequestResult/` - Core HTTP request/response models, the base service and result-level decorators
    - `Authentication/` - Built-in auth providers (Bearer, Basic, ApiKey)
    - `Crawler/` - Web crawling with robots.txt support, SignalR progress updates
    - `MemoryCache/` - `IMemoryCacheManager` helper (response caching itself is `HybridCache` in `RequestResult/HttpRequestResultServiceCache.cs`)
    - `OpenTelemetry/` - Optional OTLP integration
    - `StringConverter/` - JSON serialization abstraction (System.Text.Json default, Newtonsoft opt-in)
- `WebSpark.HttpClientUtility.Test/` - MSTest-based tests for the base package (the passing count must not decrease)
- `WebSpark.HttpClientUtility.Crawler.Test/` - MSTest-based tests for the crawler package
- `WebSpark.HttpClientUtility.Testing/` - Published test fakes (`FakeHttpResponseHandler`, `UseFakeHttpResponseHandler`); tested from the base test project
- `WebSpark.HttpClientUtility.Web/` - Demo ASP.NET Core app

## Developer Workflows

### Building & Testing

```powershell
# Restore and build (multi-targeting: net8.0, net9.0, net10.0)
dotnet restore WebSpark.HttpClientUtility.sln
dotnet build --configuration Release

# Run tests (uses MSTest, Moq for mocking)
dotnet test --configuration Release --logger "trx" --collect:"XPlat Code Coverage"
```

### Publishing Workflow

**CRITICAL**: This is a published NuGet package. Version is controlled in `.csproj` files.

**ALL NuGet package publications MUST go through GitHub Actions CI/CD pipeline. Manual publishing is strictly prohibited.**

#### Standard Release Process (ONLY Way to Publish):

1. Update version in `WebSpark.HttpClientUtility/WebSpark.HttpClientUtility.csproj` (Version property)
2. Update `CHANGELOG.md` following Keep a Changelog format
3. Commit changes: `git commit -m "chore: bump version to X.Y.Z"`
4. Tag release: `git tag vX.Y.Z && git push origin vX.Y.Z`
5. GitHub Actions (`.github/workflows/publish-nuget.yml`) **automatically and exclusively**:
    - Builds and tests
    - Packs `.nupkg` and `.snupkg` (symbol package)
    - Publishes to NuGet.org if tag starts with `v*.*.*`
    - Creates GitHub release with CHANGELOG

**NEVER**:

- ❌ Manually upload packages to NuGet.org
- ❌ Use `dotnet nuget push` locally
- ❌ Bypass the CI/CD pipeline
- ❌ Manually increment version in code changes - separate version bumps from feature work

**The GitHub Actions workflow is the single source of truth for all NuGet package releases. This ensures consistent builds, proper testing, symbol packages, and audit trails.**

## Critical Conventions

### 1. DI Registration Pattern

**Users register with ONE line**: `services.AddHttpClientUtility(options => {...})`

```csharp
// Common patterns users expect:
services.AddHttpClientUtility();                        // Basic setup
services.AddHttpClientUtilityWithCaching();             // Quick caching
services.AddHttpClientUtilityWithAllFeatures();         // Everything enabled
services.AddHttpClientUtility(o => {
    o.EnableCaching = true;
    o.EnableResilience = true;
    o.ResilienceOptions.MaxRetryAttempts = 5;
});
```

**If adding new features**, extend `HttpClientUtilityOptions` and wire up in `ServiceCollectionExtensions.AddHttpClientUtility()`: a transport concern becomes a handler on the client builder, a result-level concern a decorator around `IHttpRequestResultService`.

### 2. Request/Response Model

All HTTP operations use `HttpRequestResult<T>`:

```csharp
var request = new HttpRequestResult<WeatherData>
{
    RequestPath = "https://api.example.com/weather",
    RequestMethod = HttpMethod.Get,
    CacheDurationMinutes = 10,              // Optional caching
    AuthenticationProvider = new BearerTokenAuthenticationProvider("token", bearerLogger), // Optional; applied on every attempt
    RequestHeaders = new Dictionary<string, string> { ... }
};

var result = await _httpService.HttpSendRequestResultAsync(request);
// result.IsSuccessStatusCode, result.ResponseResults, result.StatusCode, etc.
```

**Key properties**: `RequestPath`, `RequestMethod`, `RequestBody`, `RequestHeaders`, `CacheDurationMinutes`, `CorrelationId` (auto-generated), `AuthenticationProvider`.

### 3. Testing Standards

- **Framework**: MSTest (`[TestClass]`, `[TestMethod]`, `[TestInitialize]`)
- **Mocking**: Moq library (`Mock<IInterface>`, `MockBehavior.Loose` preferred)
- **Pattern**: Arrange-Act-Assert with clear sections
- **Naming**: `MethodName_Scenario_ExpectedBehavior`

```csharp
[TestMethod]
public async Task HttpSendRequestResultAsync_WithCaching_ReturnsCachedResult()
{
    // Arrange
    var mockService = new Mock<IHttpRequestResultService>();
    var cache = new ServiceCollection().AddHybridCache().Services.BuildServiceProvider()
        .GetRequiredService<HybridCache>();
    var service = new HttpRequestResultServiceCache(mockService.Object, logger, cache);

    // Act
    var result = await service.HttpSendRequestResultAsync(request);

    // Assert
    Assert.IsTrue(result.IsSuccessStatusCode);
    mockService.Verify(x => x.HttpSendRequestResultAsync(...), Times.Once);
}
```

### 4. Nullable Reference Types

**Enabled globally** (`<Nullable>enable</Nullable>`). All public APIs must handle nullability correctly:

```csharp
public Task<HttpRequestResult<T>?> GetAsync(string? url, CancellationToken ct = default)
{
    ArgumentNullException.ThrowIfNull(url);  // Use this pattern
    // ...
}
```

### 5. XML Documentation

**Required for all public APIs**. Format:

```csharp
/// <summary>
/// Sends an HTTP request with resilience policies applied.
/// </summary>
/// <param name="request">The HTTP request configuration.</param>
/// <param name="ct">Cancellation token.</param>
/// <returns>The HTTP response result with typed data.</returns>
/// <exception cref="ArgumentNullException">When request is null.</exception>
public async Task<HttpRequestResult<T>> SendAsync<T>(HttpRequestResult<T> request, CancellationToken ct = default)
```

### 6. Code Analysis

- **WarningLevel**: 5 (highest)
- **TreatWarningsAsErrors**: true (set in `Directory.Build.props`; includes NuGet audit warnings like NU1902, so a new advisory against a dependency fails restore until the dependency is updated; do not suppress it)
- **EnableNETAnalyzers**: true
- **Suppress CA2007 in tests** (ConfigureAwait not needed)
- **Always review and fix warnings**: After writing new code, run `dotnet build` and address any warnings. Most warnings indicate real issues or non-idiomatic patterns that should be corrected before committing.

## Integration Points

### Resilience

`Microsoft.Extensions.Http.Resilience`, added in `ServiceCollectionExtensions.AddResilience` as the handler pipeline `WebSparkResilience` on the library client. Configured via `HttpRequestResultPollyOptions` (the name is kept for compatibility; configuration section of the same name):

- `MaxRetryAttempts` (default: 3; 0 disables retries) - exponential backoff with jitter from `RetryDelay`
- `RetryDelay` (default: 1 second)
- `CircuitBreakerThreshold` (default: 5) - failures in a 30-second window that open the circuit (minimum 2)
- `CircuitBreakerDuration` (default: 30 seconds; minimum 500 ms)

The retry strategy's `OnRetry` records `RequestContext["RetryCount"]` through `RetryTracking`.

### SignalR (Crawler Feature)

`Crawler/CrawlHub.cs` broadcasts crawl progress. Requires `services.AddSignalR()` in `Crawler/ServiceCollectionExtensions`.

### OpenTelemetry

**Modern OTLP-based** (Jaeger exporter removed in v1.3.0). Use `AddWebSparkOpenTelemetry()` extension:

```csharp
services.AddWebSparkOpenTelemetry(tracerBuilder => {
    // Custom tracing configuration
});
```

### Caching

`HttpRequestResultServiceCache` uses `HybridCache` (`Microsoft.Extensions.Caching.Hybrid`). Only GET and HEAD requests are cached (other methods always pass through), and only 2xx results; each caller gets its own result and payload copy; concurrent misses share one backend call. Keys include method, URL, auth provider name, headers (not `Authorization`) and the response type. Duration comes from `CacheDurationMinutes` on the request.

### Trimming

Reflection-based JSON paths carry `[RequiresUnreferencedCode]`/`[RequiresDynamicCode]`. Trim-safe callers use the `JsonTypeInfo<T>` extension (`HttpRequestResultServiceJsonExtensions`). Do not add `[UnconditionalSuppressMessage]` to hide a reflection call; use a source-generated `JsonSerializerContext` instead.

## Common Pitfalls

1. **Breaking composition order**: Telemetry stays the outermost decorator. Per-attempt handlers (authentication) go inside the resilience handler, which means they are added after it.
2. **Forgetting tests**: Every new feature needs test coverage. Run `dotnet test` before committing.
3. **Not multi-targeting**: Library code must compile for net8.0, net9.0, AND net10.0. Demo app (`WebSpark.HttpClientUtility.Web`) is net10.0 only — do not add multi-targeting to it.
4. **Blocking async**: Never use `.Result` or `.Wait()`. Library code = async all the way.
5. **Strong naming**: Assembly is signed with `HttpClientUtility.snk`. Don't change signing configuration.

## AI Agent Output Organization

**CRITICAL**: All AI-generated markdown files (`.md`) must be saved in `/.devspark.work/copilot/session-{YYYY-MM-DD}/` folders.

- Use the current date for the session folder (e.g., `/.devspark.work/copilot/session-2025-11-02/`)
- Never create `.md` files in the root directory or other locations
- This keeps AI-generated documentation organized and separate from official project documentation
- Exception: Only update existing `.md` files in root (like `README.md`, `CHANGELOG.md`) when explicitly requested

## Key Files for Changes

- Adding features: Start with `ServiceCollectionExtensions.cs`
- Request/response models: `RequestResult/HttpRequestResult<T>.cs`
- Authentication: `Authentication/IAuthenticationProvider.cs` implementations
- Caching logic: `RequestResult/HttpRequestResultServiceCache.cs`
- Resilience: `ServiceCollectionExtensions.cs` (`AddResilience`)
- Authentication on the wire: `Authentication/AuthenticationHandler.cs`
- Crawling: `Crawler/SiteCrawler.cs`, `Crawler/CrawlerOptions.cs`

## Version History Context

- **v3.0.0**: HTTP pipeline rebuilt on IHttpClientFactory handlers (resilience, authentication), HybridCache, streaming; Polly decorator removed
- **v2.5.1**: Dependency updates
- **v2.5.0**: Lockstep version bump; demo app pinned to net10.0 only; Vite manifest moved out of hidden dir
- **v2.0.0**: Package split — base package + Crawler extension package; atomic CI/CD publishing
- **v1.4.0**: Added .NET 8 LTS support, simplified DI registration
- **v1.3.2**: Fixed test reliability, improved mock patterns
- **v1.3.1**: Enhanced CurlCommandSaver with batch processing, file rotation
- **v1.3.0**: Removed deprecated Jaeger exporter, modernized OpenTelemetry to OTLP

See `CHANGELOG.md` for full history.

## Questions to Ask Before Implementing

1. Is this a transport concern (a handler on `IHttpClientBuilder`) or a result-level concern (around `IHttpRequestResultService`)? (Constitution Principle VII)
2. Should this be opt-in via `HttpClientUtilityOptions`?
3. Does this need both interface and implementation? (Follow existing patterns)
4. What's the backward compatibility impact? (This is a published library)
5. Do I need to update README, CHANGELOG, and XML docs?

## Package Split Status (Implemented)

**Status**: Implemented and released. The repository now operates as a two-package architecture.

**Objective**: Keep core HTTP functionality focused in the base package while crawler features remain isolated in the crawler extension package.

### Target Architecture

- **WebSpark.HttpClientUtility** (Base package):
    - Core HTTP utilities: authentication, caching, resilience, telemetry, concurrent requests, streaming, CURL, mock services
    - Reduced dependency footprint versus legacy monolithic packaging
    - **100% backward compatible** for non-crawler users (zero breaking changes)

- **WebSpark.HttpClientUtility.Crawler** (Crawler extension):
    - All web crawling functionality: SiteCrawler, SimpleSiteCrawler, robots.txt, SignalR progress, CSV export
    - Depends on `WebSpark.HttpClientUtility` with exact version match for lockstep releases
    - **Breaking change** for crawler users: must install crawler package and add `services.AddHttpClientCrawler()` call

### Key Decisions

- **Lockstep Versioning**: All three packages (base, Crawler, Testing) always have identical version numbers
- **Atomic Releases**: Single CI/CD workflow builds, tests, and publishes all three packages, using NuGet trusted publishing (no stored API key)
- **Shared Signing Key**: Both packages signed with `HttpClientUtility.snk` for assembly compatibility
- **Test Split**: Base and crawler tests live in separate MSTest projects (`WebSpark.HttpClientUtility.Test`, `WebSpark.HttpClientUtility.Crawler.Test`)
- **Migration Path**: "Upgrading from v1.x" section of `README.md` (non-crawler users need no code changes)

### Ongoing Maintenance Notes

When working in the split architecture:

1. Follow constitution Principle VII (pipeline composition) as described in `.knowledge/architecture/http-pipeline.md`.
2. Maintain lockstep versioning across the base, Crawler and Testing packages.
3. Keep exact-version dependency from crawler package to base package.
4. Keep CI/CD workflow atomic for build, test, pack, and publish of all three packages.
5. Ensure changelog messaging distinguishes between core-only consumers and crawler consumers when changes differ.

**Reference Documents**:

- Release notes: `CHANGELOG.md`, `[2.0.0]` entry
- Migration Guide: "Upgrading from v1.x" section of `README.md`

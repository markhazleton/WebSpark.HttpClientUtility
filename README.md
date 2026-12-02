# WebSpark.HttpClientUtility

**Drop-in HttpClient wrapper with built-in resilience, HybridCache response caching, and OpenTelemetry for .NET 8, 9 and 10—configured in one line**

[![NuGet Version](https://img.shields.io/nuget/v/WebSpark.HttpClientUtility.svg)](https://www.nuget.org/packages/WebSpark.HttpClientUtility/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/WebSpark.HttpClientUtility.svg)](https://www.nuget.org/packages/WebSpark.HttpClientUtility/)
[![Crawler Package](https://img.shields.io/nuget/v/WebSpark.HttpClientUtility.Crawler.svg?label=Crawler)](https://www.nuget.org/packages/WebSpark.HttpClientUtility.Crawler/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![Build Status](https://github.com/markhazleton/WebSpark.HttpClientUtility/actions/workflows/publish-nuget.yml/badge.svg)](https://github.com/markhazleton/WebSpark.HttpClientUtility/actions/workflows/publish-nuget.yml)
[![.NET 8-10 LTS](https://img.shields.io/badge/.NET-8--10%20LTS-512BD4.svg)](https://dotnet.microsoft.com/download/dotnet)
[![Documentation](https://img.shields.io/badge/docs-Live%20Site-blue)](https://httpclientutility.makeboldspark.com/)

**Live Site**: [https://httpclientutility.makeboldspark.com](https://httpclientutility.makeboldspark.com)
**Live Demo**: [https://httpclientdecorator.makeboldspark.com/](https://httpclientdecorator.makeboldspark.com/)

---

## About

WebSpark.HttpClientUtility demonstrates enterprise-grade HTTP client patterns for .NET — retries and circuit breaking inside `HttpClient` (Microsoft.Extensions.Http.Resilience), response caching with `HybridCache`, structured logging with correlation IDs, and OpenTelemetry tracing, all configured in a single `AddHttpClientUtility()` call.

**This repository produces three primary deliverables:**

| Deliverable | URL |
|---|---|
| 📦 NuGet packages (`WebSpark.HttpClientUtility` + Crawler + Testing) | [nuget.org/packages/WebSpark.HttpClientUtility](https://www.nuget.org/packages/WebSpark.HttpClientUtility/) |
| 📖 Static docs site (GitHub Pages) | [httpclientutility.makeboldspark.com](https://httpclientutility.makeboldspark.com/) |
| 🚀 Live demo (ASP.NET Core MVC, .NET 10) | [httpclientdecorator.makeboldspark.com](https://httpclientdecorator.makeboldspark.com/) |

> Built by [Mark Hazleton](https://markhazleton.com) — Mark Hazleton, Solutions Architect
> WebSpark.HttpClientUtility is part of the [Make Bold Spark](https://makeboldspark.com) portfolio of technical demonstrations.

---

Stop writing 50+ lines of HttpClient setup. Get enterprise-grade resilience (retries, circuit breakers), intelligent caching, structured logging with correlation IDs, and OpenTelemetry tracing in a single `AddHttpClientUtility()` call. Perfect for microservices, background workers, and web scrapers.

---

## 🚀 Why Choose WebSpark.HttpClientUtility?

**Your HTTP setup in 1 line vs. 50+**

| Feature | WebSpark.HttpClientUtility | Raw HttpClient | RestSharp | Refit |
|---------|---------------------------|----------------|-----------|-------|
| Setup Complexity | ⭐ One line | ⭐⭐⭐ 50+ lines manual | ⭐⭐ Low | ⭐⭐ Low |
| Built-in Retry/Circuit Breaker | ✅ Inside HttpClient (Microsoft.Extensions.Http.Resilience) | ❌ Manual handler setup | ❌ Manual | ❌ Manual |
| Response Caching | ✅ HybridCache, optional distributed tier | ❌ Manual | ❌ Manual | ❌ Manual |
| Correlation IDs | ✅ Automatic | ❌ Manual middleware | ❌ Manual | ❌ Manual |
| OpenTelemetry | ✅ Built-in | ❌ Manual ActivitySource | ❌ Manual | ❌ Manual |
| Structured Logging | ✅ Rich context | ❌ Manual ILogger | ⭐⭐ Basic | ⭐⭐ Basic |
| Web Crawling | ✅ Separate package | ❌ No | ❌ No | ❌ No |
| Production Trust | ✅ Comprehensive automated coverage, LTS support | ✅ Microsoft-backed | ✅ Popular (7M+ downloads) | ✅ Popular (10M+ downloads) |

**When to use WebSpark:**

- ✅ Building microservices with distributed tracing requirements
- ✅ Need resilience patterns without wiring resilience pipelines by hand
- ✅ Want intelligent caching for API rate-limit compliance
- ✅ Building web scrapers or crawlers (with Crawler package)

**When NOT to use WebSpark:**

- ❌ You need declarative, type-safe API clients (use Refit)
- ❌ You want maximum control and minimal magic (use raw HttpClient)
- ❌ Legacy .NET Framework 4.x projects (WebSpark requires .NET 8+)

---

## 🛡️ Production Trust

**Battle-Tested & Production-Ready**

- ✅ **Comprehensive automated test coverage** across .NET 8, 9, and 10
- ✅ **Source Link enabled** - step-through debugging with symbol packages (.snupkg)
- ✅ **Trimming & AOT ready** - annotated for IL trimming, with `JsonTypeInfo<T>` overloads that avoid reflection
- ✅ **Package validation** - baseline validation ensures no breaking changes
- ✅ **Zero-warning builds** - `TreatWarningsAsErrors=true` across every project
- ✅ **Continuous Integration** via GitHub Actions - every commit tested
- ✅ **Semantic Versioning** - predictable, safe upgrades
- ✅ **Zero breaking changes** within major versions - backward compatibility guaranteed
- ✅ **Framework Support:** .NET 8 (Microsoft support ended Nov 2026; still targeted so consumers are not broken), .NET 9, .NET 10 LTS (until Nov 2028) — library packages multi-target all three; demo app targets .NET 10 only
- ✅ **MIT Licensed** - free for commercial use

**Support & Maintenance**

- 🔄 **Active development** - regular updates and improvements
- 📅 **Long-term support** - each major version supported for 18+ months
- 💬 **Community support** - GitHub Discussions for questions and best practices
- 📖 **Comprehensive documentation** - [Full docs site](https://httpclientutility.makeboldspark.com/)

**Breaking Change Commitment**

We follow semantic versioning strictly:

- **Patch versions (2.0.x):** Bug fixes only, zero breaking changes
- **Minor versions (2.x.0):** New features, backward compatible
- **Major versions (x.0.0):** Breaking changes with detailed migration guides

---

## 📦 Packages

The library is delivered as focused packages:

| Package | Purpose | Size | Use When |
|---------|---------|------|----------|
| **[WebSpark.HttpClientUtility](https://www.nuget.org/packages/WebSpark.HttpClientUtility/)** | Core HTTP features | 163 KB | You need HTTP client utilities (authentication, caching, resilience, telemetry) |
| **[WebSpark.HttpClientUtility.Crawler](https://www.nuget.org/packages/WebSpark.HttpClientUtility.Crawler/)** | Web crawling extension | 75 KB | You need web crawling, robots.txt parsing, sitemap generation |
| **[WebSpark.HttpClientUtility.Testing](https://www.nuget.org/packages/WebSpark.HttpClientUtility.Testing/)** | Test fakes | small | You want to test code that uses the library without the network |

**Upgrading from v2.x?** Most code compiles unchanged; a few behaviors changed. See [Upgrading from v2.x to v3.0](#-upgrading-from-v2x-to-v30).

## 🧭 How a Request Flows (v3)

```text
IHttpRequestResultService
  Telemetry  ->  Cache (HybridCache)  ->  HttpRequestResultService
                                              |
                                              v  HttpClient "WebSparkHttpClient"
                                   Resilience (retry + circuit breaker)
                                     -> Authentication
                                       -> your handlers
                                         -> network
```

- **Result-level concerns** (telemetry, caching) wrap `IHttpRequestResultService`. A cache hit never touches the network.
- **Transport concerns** (retries, circuit breaking, authentication) are `DelegatingHandler`s inside the library's named `HttpClient`, so they see every attempt and every real status code. The circuit breaker is shared by the whole app, not reset per web request.
- **Registration is additive.** `AddHttpClientUtility(options, client => ...)` exposes the `IHttpClientBuilder`, so you can add your own handlers to the same client.

## 📚 Documentation

**[View Full Documentation →](https://httpclientutility.makeboldspark.com/)**

The complete documentation site includes:

- [Getting Started](https://httpclientutility.makeboldspark.com/getting-started/)
- [Features](https://httpclientutility.makeboldspark.com/features/)
- [API Reference](https://httpclientutility.makeboldspark.com/api-reference/)
- [Code Examples](https://httpclientutility.makeboldspark.com/examples/)
- [About](https://httpclientutility.makeboldspark.com/about/)

**[Try the Live Demo →](https://httpclientdecorator.makeboldspark.com/)**

The demo site lets you interactively explore caching, resilience, crawling, batch execution, and streaming features running on .NET 10.

## ⚡ 30-Second Quick Start

**Install**

```bash
dotnet add package WebSpark.HttpClientUtility
```

**Minimal Example (Absolute Minimum)**

```csharp
// Program.cs
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClientUtility();
var app = builder.Build();

app.MapGet("/weather", async (IHttpRequestResultService http) =>
{
    var request = new HttpRequestResult<WeatherData>
    {
        RequestPath = "https://api.weather.com/forecast?city=Seattle",
        RequestMethod = HttpMethod.Get
    };
    var result = await http.HttpSendRequestResultAsync(request);
    return result.IsSuccessStatusCode ? Results.Ok(result.ResponseResults) : Results.Problem();
});

app.Run();

record WeatherData(string City, int Temp);
```

That's it! You now have:

- ✅ Automatic correlation IDs for tracing
- ✅ Structured logging with request/response details
- ✅ Request timing telemetry
- ✅ Proper error handling and exception management
- ✅ Support for .NET 8 LTS, .NET 9, and .NET 10

<details>
<summary>📖 Show more: Service-based pattern with error handling</summary>

```csharp
// Program.cs
builder.Services.AddHttpClientUtility(options =>
{
    options.EnableCaching = true;      // Cache responses
    options.EnableResilience = true;   // Retry on failure
});

// WeatherService.cs
public class WeatherService
{
    private readonly IHttpRequestResultService _http;
    private readonly ILogger<WeatherService> _logger;

    public WeatherService(
        IHttpRequestResultService http,
        ILogger<WeatherService> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<WeatherData?> GetWeatherAsync(string city)
    {
        var request = new HttpRequestResult<WeatherData>
        {
            RequestPath = $"https://api.weather.com/forecast?city={city}",
            RequestMethod = HttpMethod.Get,
            CacheDurationMinutes = 10  // Cache for 10 minutes
        };

        var result = await _http.HttpSendRequestResultAsync(request);

        if (!result.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Weather API failed: {StatusCode} - {Error}",
                result.StatusCode,
                string.Join("; ", result.ErrorList)
            );
            return null;
        }

        return result.ResponseResults;
    }
}
```

</details>

<details>
<summary>📖 Show more: Full-featured with auth and observability</summary>

```csharp
// Program.cs - Advanced configuration
builder.Services.AddHttpClientUtility(
    options =>
    {
        options.EnableCaching = true;
        options.EnableResilience = true;
        options.ResilienceOptions.MaxRetryAttempts = 3;
        options.ResilienceOptions.RetryDelay = TimeSpan.FromSeconds(2);
    },
    // The library's HttpClient is yours to configure (default timeout: 100 seconds)
    client => client.ConfigureHttpClient(c => c.Timeout = TimeSpan.FromSeconds(30)));

// WeatherService.cs - Advanced usage
public async Task<WeatherData?> GetWeatherWithAuthAsync(string city, string apiKey)
{
    var request = new HttpRequestResult<WeatherData>
    {
        RequestPath = $"https://api.weather.com/forecast?city={city}",
        RequestMethod = HttpMethod.Get,
        CacheDurationMinutes = 10,
        RequestHeaders = new Dictionary<string, string>
        {
            ["X-API-Key"] = apiKey
        }
    };

    var result = await _http.HttpSendRequestResultAsync(request);

    // Correlation ID is automatically logged and propagated
    _logger.LogInformation(
        "Weather request completed in {Duration}ms with correlation {CorrelationId}",
        result.RequestDurationMilliseconds,
        result.CorrelationId
    );

    return result.IsSuccessStatusCode ? result.ResponseResults : null;
}
```

</details>

### Web Crawling Features (Crawler Package)

**Install Both Packages**

```bash
dotnet add package WebSpark.HttpClientUtility
dotnet add package WebSpark.HttpClientUtility.Crawler
```

**Register Services**

```csharp
// Program.cs
builder.Services.AddHttpClientUtility();
builder.Services.AddHttpClientCrawler();  // Adds crawler features
```

The crawler uses its own request pipeline: an HTTP client that follows redirects and keeps cookies. It does not replace the `IHttpRequestResultService` you configured with `AddHttpClientUtility`, so your caching, resilience and telemetry settings still apply to the rest of your app, whichever order you call the two methods in.

**Use Crawler**

```csharp
public class SiteAnalyzer
{
    private readonly ISiteCrawler _crawler;
    
    public SiteAnalyzer(ISiteCrawler crawler) => _crawler = crawler;

    public async Task<CrawlDomainViewModel> AnalyzeSiteAsync(string url)
    {
        var options = new CrawlerOptions
        {
            MaxDepth = 3,
            MaxPages = 100,
            RespectRobotsTxt = true
        };
        
        return await _crawler.CrawlAsync(url, options);
    }
}
```

## 🚀 Features

### Base Package Features

- **Simple API** - Intuitive request/response model
- **Authentication** - Bearer token, Basic auth, API key providers
- **Correlation IDs** - Automatic tracking across distributed systems
- **Structured Logging** - Rich context in all log messages
- **Telemetry** - Request timing and performance metrics
- **Error Handling** - Standardized exception processing
- **Type-Safe** - Strongly-typed request and response models
- **Caching** - `HybridCache` response caching: only successful responses, one backend call for concurrent misses, a private copy per caller, optional distributed tier (optional)
- **Resilience** - Retries with exponential backoff and jitter, plus a circuit breaker, inside `HttpClient` via Microsoft.Extensions.Http.Resilience (optional)
- **Extensible Pipeline** - Add your own `DelegatingHandler`s to the library's `HttpClient`
- **AOT-friendly JSON** - `JsonTypeInfo<T>` overloads read and cache responses without reflection
- **Concurrent Requests** - Parallel request processing
- **Fire-and-Forget** - Background request execution
- **Streaming** - Efficient handling of large responses
- **OpenTelemetry** - Full observability integration (optional)
- **Batch Execution** - Environment x user x request orchestration with progress and statistics (optional)
- **CURL Export** - Generate CURL commands for debugging
- **Source Link** - Step-through debugging with symbol packages
- **Trimming/AOT Ready** - Trimming annotations throughout; use the `JsonTypeInfo<T>` overloads in trimmed apps
- **Package Validation** - Baseline validation ensures stability

### Crawler Package Features

- **Site Crawling** - Full website crawling with depth control
- **Robots.txt** - Automatic compliance with robots.txt rules
- **Sitemap Generation** - Create XML sitemaps from crawl results
- **HTML Parsing** - Extract links and metadata with HtmlAgilityPack
- **SignalR Progress** - Real-time crawl progress updates
- **CSV Export** - Export crawl results to CSV files
- **Performance Tracking** - Monitor crawl speed and efficiency

## 📚 Common Scenarios

### Enable Caching

```csharp
builder.Services.AddHttpClientUtility(options =>
{
    options.EnableCaching = true;
});

// In your service
var request = new HttpRequestResult<Product>
{
    RequestPath = "https://api.example.com/products/123",
    RequestMethod = HttpMethod.Get,
    CacheDurationMinutes = 10  // Cache for 10 minutes
};
```

Only successful (2xx) responses to GET and HEAD requests are cached; POST, PUT, PATCH and DELETE always reach the API. Each caller gets its own copy of the result, and concurrent requests for the same key share one call to the API. Register an `IDistributedCache` (for example Redis) and `HybridCache` uses it as a second tier automatically. `result.RequestContext["CacheHit"]` tells you where a response came from.

### Add Resilience (Retry + Circuit Breaker)

```csharp
builder.Services.AddHttpClientUtility(options =>
{
    options.EnableResilience = true;
    options.ResilienceOptions.MaxRetryAttempts = 3;                  // 0 disables retries
    options.ResilienceOptions.RetryDelay = TimeSpan.FromSeconds(2);  // base delay, exponential with jitter
    options.ResilienceOptions.CircuitBreakerThreshold = 5;           // failures in 30s that open the circuit (min 2)
    options.ResilienceOptions.CircuitBreakerDuration = TimeSpan.FromSeconds(30); // min 0.5s
});
```

Transient failures (5xx, 408, 429 and network errors) are retried; other 4xx responses come straight back. When a request was retried, `result.RequestContext["RetryCount"]` holds the number of retries. Prefer a different strategy? Leave `EnableResilience` off and add your own, for example `client => client.AddStandardResilienceHandler()`.

#### Configuration Binding (TimeSpan and Seconds Aliases)

Both configuration styles are supported under `HttpRequestResultPollyOptions` (the section name is unchanged in v3). Values set in the `AddHttpClientUtility` callback win over configuration:

```json
{
    "HttpRequestResultPollyOptions": {
        "MaxRetryAttempts": 3,
        "RetryDelay": "00:00:02",
        "CircuitBreakerThreshold": 5,
        "CircuitBreakerDuration": "00:00:30"
    }
}
```

```json
{
    "HttpRequestResultPollyOptions": {
        "MaxRetryAttempts": 3,
        "RetryDelaySeconds": 2,
        "CircuitBreakerThreshold": 5,
        "CircuitBreakerDurationSeconds": 30
    }
}
```

### Enable Batch Execution Orchestration

```csharp
builder.Services.AddHttpClientUtility(options =>
{
    options.EnableBatchExecution = true;
    options.EnableResilience = true;
});

var configuration = new BatchExecutionConfiguration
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

var batchService = serviceProvider.GetRequiredService<IBatchExecutionService>();
var result = await batchService.ExecuteAsync(configuration);
```

### Extend the HttpClient Pipeline

```csharp
builder.Services.AddTransient<ApiKeyHandler>();
builder.Services.AddHttpClientUtility(
    options => options.EnableResilience = true,
    client => client.AddHttpMessageHandler<ApiKeyHandler>()); // runs inside resilience, on every attempt
```

### Trimmed and Native AOT Apps

```csharp
[JsonSerializable(typeof(Product))]
internal partial class AppJsonContext : JsonSerializerContext;

// Reads (and caches) the response with source-generated metadata instead of reflection
var result = await http.HttpSendRequestResultAsync(request, AppJsonContext.Default.Product);
```

### Test Through the Real Pipeline

```csharp
// WebSpark.HttpClientUtility.Testing: only the network is fake; retries, auth and caching still run
var fake = new FakeHttpResponseHandler();
fake.ForRequest("/api/products")
    .RespondWith(HttpStatusCode.ServiceUnavailable)
    .ThenOnNextRequest()
    .RespondWith(HttpStatusCode.OK, new Product("Widget"));

services.AddHttpClientUtility(options => options.EnableResilience = true);
services.UseFakeHttpResponseHandler(fake);
```

### All Features Enabled

```csharp
builder.Services.AddHttpClientUtilityWithAllFeatures();
```

## 🔄 Upgrading from v2.x to v3.0

Most code compiles unchanged: `HttpRequestResult<T>`, `IHttpRequestResultService` and `AddHttpClientUtility(...)` keep their shape. What changed, and why:

| Change | What to do |
|---|---|
| `HttpRequestResultServicePolly` and the direct Polly dependency are removed. Resilience now runs inside `HttpClient`, where it sees real failures (the old decorator sat outside a layer that turns failures into values, so it never retried). | Use `EnableResilience = true`. If you composed decorators by hand, call `AddHttpClientUtility` instead. |
| `HttpRequestResultServiceCache` takes `HybridCache` instead of `IMemoryCache`. | Use `EnableCaching = true`, or pass `HybridCache` (`services.AddHybridCache()`). |
| Only successful (2xx) responses to GET and HEAD are cached; the cache key includes the response type. | Nothing, unless you relied on cached failures or cached POST responses. |
| `CacheDurationMinutes` defaults to `0` (was `1`). | Set `CacheDurationMinutes` on each request you want cached. |
| `RequestContext` keys `MaxRetries`, `CircuitState` and `FinalCircuitState` are gone. `RetryCount` remains (present only when a retry happened). | Read circuit state from resilience telemetry instead. |
| The circuit breaker is ratio-based: `CircuitBreakerThreshold` is the number of failures in a 30-second window (minimum 2); `CircuitBreakerDuration` minimum is 500 ms. | Check thresholds of 1 or very short durations. |
| The default `User-Agent` is `WebSpark.HttpClientUtility/{version}` (was a 2017 Chrome string); `Accept-Language: en-US` is no longer sent. | Set either header in `RequestHeaders` if an API needs it. |
| `AddWebSparkOpenTelemetry()` no longer sets `service.name`. | Name your service: `services.AddOpenTelemetry().ConfigureResource(r => r.AddService("my-app"))`. |
| `HttpClient:StreamingThreshold` now defaults to 10 MB when not set (it was effectively 0). | Nothing; set the key to change it. |

See [CHANGELOG.md](CHANGELOG.md) for the full list.

## 🔄 Upgrading from v1.x

### If You DON'T Use Web Crawling

**No code changes required!** Simply upgrade:

```bash
dotnet add package WebSpark.HttpClientUtility
```

Your existing code continues to work exactly as before. All core HTTP features (authentication, caching, resilience, telemetry, etc.) are still in the base package with the same API.

### If You DO Use Web Crawling

Three simple steps to migrate:

**Step 1**: Install the crawler package

```bash
dotnet add package WebSpark.HttpClientUtility.Crawler
```

**Step 2**: Add using directive

```csharp
using WebSpark.HttpClientUtility.Crawler;
```

**Step 3**: Update service registration

```csharp
// v1.x (old)
services.AddHttpClientUtility();

// v2.0 (new)
services.AddHttpClientUtility();
services.AddHttpClientCrawler();  // Add this line
```

That's it! Your crawler code (ISiteCrawler, SiteCrawler, SimpleSiteCrawler, etc.) works identically after these changes.

**Need Help?** See the [detailed migration guide](https://httpclientutility.makeboldspark.com/getting-started/) or [open an issue](https://github.com/markhazleton/WebSpark.HttpClientUtility/issues).

## 📖 Documentation

- **[Getting Started](https://httpclientutility.makeboldspark.com/getting-started/)** - Complete walkthrough
- **[Features](https://httpclientutility.makeboldspark.com/features/)** - All feature documentation
- **[API Reference](https://httpclientutility.makeboldspark.com/api-reference/)** - Complete API documentation
- **[Examples](https://httpclientutility.makeboldspark.com/examples/)** - Code scenarios and patterns
- **[About](https://httpclientutility.makeboldspark.com/about/)** - Project background and contributing

## 🎓 Sample Projects

Explore the live demo at [httpclientdecorator.makeboldspark.com](https://httpclientdecorator.makeboldspark.com/) — it demonstrates all major features interactively:

- Simple GET/POST requests with correlation ID tracking
- Response caching with configurable duration
- Retry and circuit breaker patterns inside HttpClient
- Concurrent parallel request processing
- Web crawler with robots.txt compliance
- Batch execution with environment/user orchestration
- Real-time SignalR progress updates
- Streaming large responses

## 🤝 Contributing

Contributions are welcome! See our [Contributing Guide](https://httpclientutility.makeboldspark.com/about/) for details.

1. Fork the repository
2. Create a feature branch
3. Add tests for your changes
4. Ensure all tests pass
5. Submit a pull request

## 📊 Project Stats

- **Comprehensive automated test coverage** across .NET 8, 9, and 10
- **Supports .NET 8 LTS, .NET 9, & .NET 10**
- **MIT Licensed** - Free for commercial use
- **Active Maintenance** - Regular updates

## 📦 Related Packages

| Package | Purpose | Status |
|---------|---------|--------|
| [WebSpark.HttpClientUtility.Testing](https://nuget.org/packages/WebSpark.HttpClientUtility.Testing) | Test helpers & fakes for unit testing | ✅ Available (v2.1.0+) |

**Testing Package Features:**

- **FakeHttpResponseHandler** - Mock HTTP responses without network calls
- **Fluent API** - Easy test setup with `ForRequest().RespondWith()`
- **Sequential Responses** - Test retry behavior with multiple responses
- **Request Verification** - Assert requests were made correctly
- **Latency Simulation** - Test timeout scenarios

```bash
dotnet add package WebSpark.HttpClientUtility.Testing
```

See the [Testing documentation](https://httpclientutility.makeboldspark.com/testing/) for examples.

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🔗 Links

- [GitHub Repository](https://github.com/markhazleton/WebSpark.HttpClientUtility)
- [NuGet Package](https://www.nuget.org/packages/WebSpark.HttpClientUtility)
- [Docs Site](https://httpclientutility.makeboldspark.com/)
- [Live Demo](https://httpclientdecorator.makeboldspark.com/)
- [Changelog](CHANGELOG.md)
- [Issue Tracker](https://github.com/markhazleton/WebSpark.HttpClientUtility/issues)
- [Discussions](https://github.com/markhazleton/WebSpark.HttpClientUtility/discussions)

---

**Questions or Issues?** [Open an issue](https://github.com/markhazleton/WebSpark.HttpClientUtility/issues) or [start a discussion](https://github.com/markhazleton/WebSpark.HttpClientUtility/discussions)!

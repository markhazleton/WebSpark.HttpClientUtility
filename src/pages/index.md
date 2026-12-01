---
layout: layouts/base.njk
title: Home
description: A .NET library that wraps HttpClient with retries, circuit breakers, response caching, OpenTelemetry and batch execution, set up in one line.
permalink: /
---

<section class="hero">
  <div class="container">
    <div class="hero-inner">
      <p class="eyebrow">Open source .NET library</p>
      <h1>HttpClient, <span class="hero-accent">without the boilerplate.</span></h1>
      <p class="hero-tagline">WebSpark.HttpClientUtility gives you typed requests, retries, circuit breakers, caching and telemetry behind one interface. You register it in one line and turn on only what you need.</p>
      <div class="hero-stats">
        <span class="stat">Version <strong>{{ nuget.version }}</strong></span>
        <span class="stat"><strong>{{ nuget.displayDownloads }}</strong> downloads</span>
        <span class="stat">.NET <strong>8, 9 and 10</strong></span>
        <span class="stat"><strong>MIT</strong> license</span>
      </div>
      <div class="hero-cta">
        <code>dotnet add package WebSpark.HttpClientUtility</code>
      </div>
      <div class="cta-buttons">
        <a href="{{ '/getting-started/' | url }}" class="button primary">Get started</a>
        <a href="{{ site.demoUrl }}" class="button secondary" target="_blank" rel="noopener noreferrer">Try the live demo</a>
      </div>
    </div>
  </div>
</section>

<div class="container home-content">

## Why use it

- **One line to set up.** Call `AddHttpClientUtility()` and inject `IHttpRequestResultService`.
- **Less code to own.** Serialization, headers, correlation IDs and error handling are done for you.
- **Features you opt in to.** Caching, resilience and telemetry are decorators. Leave off what you don't need.
- **Tested on every target.** The full suite runs on .NET 8, 9 and 10, and builds fail on any warning.

## What you get

**One-line registration.**
No configuration classes to write. Call `services.AddHttpClientUtility()` and start sending requests.

**Retries and circuit breakers.**
Polly policies for retry, backoff, circuit breaking and timeouts, with sensible defaults.

**Response caching.**
Set a cache duration per request. Repeat calls are served from memory.

**Telemetry and logging.**
OpenTelemetry tracing and structured logs, with a correlation ID on every request.

**Web crawling.**
A companion package that respects robots.txt, reports progress over SignalR and crawls concurrently.

**Authentication.**
Bearer token, Basic and API key providers out of the box.

## A quick example

```csharp
// Register the services and the features you want
builder.Services.AddHttpClientUtility(options => {
    options.EnableCaching = true;
    options.EnableResilience = true;
    options.EnableTelemetry = true;
});

// Send a request with retries and caching
var request = new HttpRequestResult<WeatherData>
{
    RequestPath = "https://api.example.com/weather",
    RequestMethod = HttpMethod.Get,
    CacheDurationMinutes = 10, // Optional caching
    AuthenticationProvider = new BearerTokenAuthenticationProvider("your-token")
};

var result = await _httpService.HttpSendRequestResultAsync(request);

if (result.IsSuccessStatusCode)
{
    var weather = result.ResponseResults;
    Console.WriteLine($"Temperature: {weather.Temperature}°C");
}
```

## What's in the package

- **Core service:** `IHttpRequestResultService` for typed HTTP requests
- **Caching:** response caching with an expiry you set
- **Resilience:** Polly retry and circuit breaker policies
- **Telemetry:** OpenTelemetry metrics and tracing
- **Batch execution:** environment x user x request runs with progress and percentiles
- **Authentication:** Bearer, Basic and API key providers
- **Testing:** a mock service for unit tests
- **Web crawler:** in the separate `WebSpark.HttpClientUtility.Crawler` package

## How it fits together

Features are composed with the **decorator pattern**. Each layer wraps the one inside it:

1. **Base service:** core HTTP requests
2. **Cache decorator:** adds caching (optional)
3. **Resilience decorator:** adds Polly policies (optional)
4. **Telemetry decorator:** adds metrics and tracing (optional)

You get only the layers you turn on, and each one can be tested on its own.

## Supported frameworks

- .NET 10
- .NET 9
- .NET 8 (still targeted; Microsoft support ended November 2026)

## License

MIT. Free for commercial and open source use.

<div class="cta-buttons">
  <a href="{{ '/getting-started/' | url }}" class="button primary">Get started</a>
  <a href="{{ '/features/' | url }}" class="button secondary">See every feature</a>
</div>

</div>

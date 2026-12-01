---
layout: layouts/base.njk
title: Crawler scenarios
description: Crawler examples for site analysis and live progress reporting.
permalink: /examples/crawler-harvested-scenarios/
---

# Crawler scenarios

Crawler examples for site analysis and live progress reporting, carried over from the original demo.

## Register crawler services

```csharp
builder.Services.AddHttpClientUtility();
builder.Services.AddHttpClientCrawler();
builder.Services.AddSignalR();
```

## Run a site analysis crawl

```csharp
var crawler = serviceProvider.GetRequiredService<ISiteCrawler>();

var options = new CrawlerOptions
{
    BaseUrl = "https://example.com",
    MaxDepth = 3,
    MaxPages = 250,
    RespectRobotsTxt = true,
    CrawlDelayMs = 200
};

var result = await crawler.CrawlAsync(options.BaseUrl, options);
```

## Stream progress to SignalR

```csharp
public class CrawlHub : Hub
{
}

// During crawl processing
await hubContext.Clients.All.SendAsync("UrlFound", pagesDiscovered, cancellationToken);
```

## Operational guidance

- Keep crawl depth/page limits conservative in shared or production environments.
- Respect robots.txt and identify your crawler user agent.
- Use progress broadcasts for operator feedback rather than blocking UI calls.
- Persist summary output (CSV or structured logs) for auditability.
using Microsoft.AspNetCore.Mvc;
using WebSpark.HttpClientUtility.Web.Models;

namespace WebSpark.HttpClientUtility.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        var features = new List<FeatureCardViewModel>
        {
            new()
            {
                Title = "Basic HTTP",
                Description = "Typed GET and POST calls with JSON handled for you.",
                Icon = "bi-globe2",
                DemoUrl = "/BasicHttp",
                Category = "Core",
                KeyFeatures = new() { "GET, POST, PUT and DELETE", "Typed responses", "Automatic JSON serialization" },
                BadgeText = "Start here"
            },
            new()
            {
                Title = "Request result",
                Description = "Every call returns its timing, correlation ID and errors in one object.",
                Icon = "bi-clipboard-data",
                DemoUrl = "/RequestResult",
                Category = "Core",
                KeyFeatures = new() { "Correlation tracking", "Caller information", "Full request context" },
                BadgeText = "Core"
            },
            new()
            {
                Title = "Configuration and logging",
                Description = "Set the library up in one line, then tune logging to the level you need.",
                Icon = "bi-sliders",
                DemoUrl = "/Configuration",
                Category = "Core",
                KeyFeatures = new() { "appsettings.json setup", "Log levels", "cURL logging", "Per-environment settings" },
                BadgeText = "Start here"
            },
            new()
            {
                Title = "Resilience",
                Description = "Retries and a circuit breaker inside HttpClient, so a flaky dependency stays a small problem.",
                Icon = "bi-shield-check",
                DemoUrl = "/Resilience",
                Category = "Reliability and speed",
                KeyFeatures = new() { "Automatic retries", "Circuit breaker", "Exponential backoff" },
                BadgeText = "Advanced"
            },
            new()
            {
                Title = "Response caching",
                Description = "Serve repeat requests from memory with a cache duration you control.",
                Icon = "bi-lightning",
                DemoUrl = "/Caching",
                Category = "Reliability and speed",
                KeyFeatures = new() { "In-memory caching", "Hit and miss tracking", "Configurable duration" },
                BadgeText = "Performance"
            },
            new()
            {
                Title = "Concurrent requests",
                Description = "Run many HTTP calls in parallel with a ceiling you set.",
                Icon = "bi-diagram-3",
                DemoUrl = "/Concurrent",
                Category = "Reliability and speed",
                KeyFeatures = new() { "Parallel execution", "Controlled concurrency", "Aggregated results" },
                BadgeText = "Performance"
            },
            new()
            {
                Title = "Authentication",
                Description = "Attach API keys, bearer tokens or basic credentials without hand-built headers.",
                Icon = "bi-key",
                DemoUrl = "/Authentication",
                Category = "Security and insight",
                KeyFeatures = new() { "API key", "Bearer token", "Basic auth", "Custom providers" },
                BadgeText = "Security"
            },
            new()
            {
                Title = "Telemetry",
                Description = "OpenTelemetry tracing and metrics, ready for the collector you already run.",
                Icon = "bi-activity",
                DemoUrl = "/Telemetry",
                Category = "Security and insight",
                KeyFeatures = new() { "OpenTelemetry", "Request tracking", "Performance metrics" },
                BadgeText = "Observability"
            },
            new()
            {
                Title = "Utilities",
                Description = "Fire-and-forget tasks, cURL generation and query-string helpers.",
                Icon = "bi-tools",
                DemoUrl = "/Utilities",
                Category = "Tools",
                KeyFeatures = new() { "Fire and forget", "cURL generator", "Query-string builders" },
                BadgeText = "Tools"
            }
        };

        return View(features);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View();
    }
}

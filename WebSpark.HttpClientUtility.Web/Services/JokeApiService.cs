using System.Diagnostics;
using WebSpark.HttpClientUtility.ClientService;
using WebSpark.HttpClientUtility.RequestResult;
using WebSpark.HttpClientUtility.Web.Models;

namespace WebSpark.HttpClientUtility.Web.Services;

/// <summary>
/// Service demonstrating all WebSpark.HttpClientUtility features using the Joke API
/// </summary>
public class JokeApiService
{
  private readonly IHttpClientService _httpClientService;
    private readonly IHttpRequestResultService _requestResultService;
    private readonly ILogger<JokeApiService> _logger;
    private readonly HttpClientUtilityOptions _options;
    private const string _baseUrl = "https://v2.jokeapi.dev";

    public JokeApiService(
        IHttpClientService httpClientService,
        IHttpRequestResultService requestResultService,
        HttpClientUtilityOptions options,
        ILogger<JokeApiService> logger)
 {
        _httpClientService = httpClientService;
        _requestResultService = requestResultService;
        _options = options;
        _logger = logger;
    }

    #region Basic IHttpClientService Demos

    /// <summary>
/// Demo: Basic GET request using IHttpClientService
    /// </summary>
    public async Task<DemoResultViewModel> GetJokeBasicAsync(string category = "Any")
    {
        var stopwatch = Stopwatch.StartNew();
try
        {
            var requestUri = new Uri($"{_baseUrl}/joke/{category}?safe-mode");
   var result = await _httpClientService.GetAsync<JokeResponse>(requestUri, CancellationToken.None);

   stopwatch.Stop();

     return new DemoResultViewModel
     {
   Success = result.IsSuccess,
       Title = "Basic GET request",
                Description = "A typed GET call with IHttpClientService.GetAsync<T>.",
      Data = result.Content,
        DurationMs = stopwatch.ElapsedMilliseconds,
      StatusCode = result.StatusCode,
      RequestUrl = requestUri.ToString(),
                CodeSample = GetCodeSample("BasicGet")
            };
     }
  catch (Exception ex)
        {
      stopwatch.Stop();
        _logger.LogError(ex, "Error in GetJokeBasicAsync");
            return new DemoResultViewModel
            {
                Success = false,
  Title = "Basic GET request",
      ErrorMessage = ex.Message,
                DurationMs = stopwatch.ElapsedMilliseconds
            };
        }
    }

    /// <summary>
    /// Demo: POST request using IHttpClientService
    /// </summary>
    public async Task<DemoResultViewModel> PostJokeSubmissionAsync(string jokeText)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
        // Note: Joke API doesn't have a POST endpoint, this is for demonstration
            var requestUri = new Uri($"{_baseUrl}/submit");
        var payload = new { joke = jokeText, category = "Programming" };

            // This will fail (404) but demonstrates the POST pattern
     var result = await _httpClientService.PostAsync<object, JokeResponse>(
            requestUri,
      payload,
     CancellationToken.None);

        stopwatch.Stop();

        return new DemoResultViewModel
 {
    Success = result.IsSuccess,
         Title = "POST request",
        Description = "A POST with a payload, using IHttpClientService.PostAsync<T, TResult>.",
       Data = result.Content,
             DurationMs = stopwatch.ElapsedMilliseconds,
   StatusCode = result.StatusCode,
        RequestUrl = requestUri.ToString(),
    CodeSample = GetCodeSample("BasicPost")
            };
        }
catch (Exception ex)
        {
  stopwatch.Stop();
            return new DemoResultViewModel
            {
                Success = false,
      Title = "POST request",
        ErrorMessage = ex.Message,
     DurationMs = stopwatch.ElapsedMilliseconds,
     CodeSample = GetCodeSample("BasicPost")
       };
  }
    }

    #endregion

    #region HttpRequestResult Demos

    /// <summary>
    /// Demo: Using HttpRequestResult pattern with full context
    /// </summary>
    public async Task<DemoResultViewModel> GetJokeWithContextAsync(string category = "Programming")
    {
        var request = new HttpRequestResult<JokeResponse>
        {
            RequestPath = $"{_baseUrl}/joke/{category}?safe-mode",
 RequestMethod = HttpMethod.Get,
   IsDebugEnabled = true
        };

        var result = await _requestResultService.HttpSendRequestResultAsync(request);

    return new DemoResultViewModel
        {
            Success = result.IsSuccessStatusCode,
            Title = "Request with full context",
            Description = "HttpRequestResult returns the correlation ID, timing and full error detail with the response.",
       Data = result.ResponseResults,
        DurationMs = result.RequestDurationMilliseconds,
            StatusCode = result.StatusCode,
            CorrelationId = result.CorrelationId,
       ErrorMessage = result.ErrorList.Any() ? string.Join(", ", result.ErrorList) : null,
            RequestUrl = request.RequestPath,
Metrics = new Dictionary<string, object>
         {
              ["CorrelationId"] = result.CorrelationId,
            ["RequestStartTime"] = result.RequestStartTimestamp,
          ["Duration"] = result.RequestDurationMilliseconds
},
            CodeSample = GetCodeSample("RequestResult")
        };
    }

    /// <summary>
    /// Demo: Request with custom headers
    /// </summary>
    public async Task<DemoResultViewModel> GetJokeWithHeadersAsync()
    {
        var request = new HttpRequestResult<JokeResponse>
        {
            RequestPath = $"{_baseUrl}/joke/Any?safe-mode",
            RequestMethod = HttpMethod.Get,
  RequestHeaders = new Dictionary<string, string>
   {
          ["X-Demo-Header"] = "WebSpark-Demo",
                ["X-Request-Time"] = DateTime.UtcNow.ToString("O")
     }
        };

        var result = await _requestResultService.HttpSendRequestResultAsync(request);

     return new DemoResultViewModel
 {
            Success = result.IsSuccessStatusCode,
            Title = "Request with custom headers",
            Description = "Custom headers added to the request and carried through.",
 Data = result.ResponseResults,
            DurationMs = result.RequestDurationMilliseconds,
          StatusCode = result.StatusCode,
         CorrelationId = result.CorrelationId,
       RequestUrl = request.RequestPath,
            CodeSample = GetCodeSample("CustomHeaders")
        };
    }

    #endregion

    #region Caching Demos

    /// <summary>
    /// Demo: Cached request (caching is enabled in Program.cs)
    /// </summary>
    public async Task<DemoResultViewModel> GetJokeCachedAsync(string category = "Programming")
    {
        var request = new HttpRequestResult<JokeResponse>
    {
            RequestPath = $"{_baseUrl}/joke/{category}?safe-mode&id=1",
      RequestMethod = HttpMethod.Get,
          CacheDurationMinutes = 5 // Cache for 5 minutes
        };

    var result = await _requestResultService.HttpSendRequestResultAsync(request);

  var isCacheHit = result.RequestContext.TryGetValue("CacheHit", out var cacheHit) && 
               cacheHit is bool hitBool && hitBool;

 return new DemoResultViewModel
        {
    Success = result.IsSuccessStatusCode,
            Title = "Cached request",
            Description = $"Response {(isCacheHit ? "retrieved from cache" : "fetched from API and cached")}",
       Data = result.ResponseResults,
  DurationMs = result.RequestDurationMilliseconds,
   StatusCode = result.StatusCode,
CorrelationId = result.CorrelationId,
     IsCached = isCacheHit,
         RequestUrl = request.RequestPath,
            Metrics = new Dictionary<string, object>
     {
 ["CacheHit"] = isCacheHit,
    ["CacheDuration"] = "5 minutes",
     ["CacheAge"] = result.RequestContext.TryGetValue("CacheAge", out var age) ? age : "N/A"
    },
      CodeSample = GetCodeSample("Caching")
        };
    }

    #endregion

    #region Resilience Demos

    /// <summary>
    /// Demo: Request with retry logic (simulated failure)
    /// </summary>
    public async Task<DemoResultViewModel> GetJokeWithRetryAsync()
    {
      // Using an invalid endpoint to trigger retries
        var request = new HttpRequestResult<JokeResponse>
        {
            RequestPath = $"{_baseUrl}/joke/InvalidCategory",
      RequestMethod = HttpMethod.Get,
        IsDebugEnabled = true
        };

        var result = await _requestResultService.HttpSendRequestResultAsync(request);
        var resilience = _options.ResilienceOptions;

        return new DemoResultViewModel
    {
            Success = result.IsSuccessStatusCode,
 Title = "Request with retry logic",
   Description = "A 400 is a client error, so the resilience handler returns it without retrying. 5xx, 408, 429 and network failures are retried.",
            Data = result.ResponseResults,
            ErrorMessage = result.ErrorList.Any() ? string.Join(", ", result.ErrorList) : null,
     DurationMs = result.RequestDurationMilliseconds,
          StatusCode = result.StatusCode,
   CorrelationId = result.CorrelationId,
 RequestUrl = request.RequestPath,
         Metrics = new Dictionary<string, object>
   {
      ["ResilienceEnabled"] = _options.EnableResilience,
      ["RetriesMade"] = result.RequestContext.TryGetValue("RetryCount", out var retries) ? retries : 0,
      ["MaxRetryAttempts"] = resilience.MaxRetryAttempts,
      ["RetryBackoff"] = $"Exponential with jitter, from {resilience.RetryDelay.TotalSeconds:0.##}s",
      ["CircuitBreaker"] = $"Opens after {resilience.CircuitBreakerThreshold} failures in 30s, for {resilience.CircuitBreakerDuration.TotalSeconds:0}s"
 },
            CodeSample = GetCodeSample("Retry")
  };
    }

    #endregion

    #region Concurrent Processing Demos

    /// <summary>
    /// Demo: Fetch multiple jokes concurrently
    /// </summary>
    public async Task<DemoResultViewModel> GetMultipleJokesConcurrentAsync(int count = 5)
    {
        var stopwatch = Stopwatch.StartNew();
   var categories = new[] { "Programming", "Misc", "Dark", "Pun", "Spooky" };
        var tasks = new List<Task<HttpRequestResult<JokeResponse>>>();

 for (int i = 0; i < Math.Min(count, categories.Length); i++)
{
         var request = new HttpRequestResult<JokeResponse>
        {
          RequestPath = $"{_baseUrl}/joke/{categories[i]}?safe-mode",
          RequestMethod = HttpMethod.Get
            };
            tasks.Add(_requestResultService.HttpSendRequestResultAsync(request));
        }

var results = await Task.WhenAll(tasks);
        stopwatch.Stop();

        var jokes = results
      .Where(r => r.IsSuccessStatusCode && r.ResponseResults != null)
    .Select(r => r.ResponseResults!)
 .ToList();

 return new DemoResultViewModel
        {
     Success = jokes.Any(),
            Title = "Concurrent requests",
            Description = $"Fetched {jokes.Count} jokes concurrently with Task.WhenAll.",
            Data = jokes,
            DurationMs = stopwatch.ElapsedMilliseconds,
            StatusCode = System.Net.HttpStatusCode.OK,
            RequestUrl = $"{_baseUrl}/joke/[Multiple]",
            Metrics = new Dictionary<string, object>
      {
        ["TotalRequests"] = count,
["SuccessfulRequests"] = jokes.Count,
           ["FailedRequests"] = count - jokes.Count,
   ["AverageDuration"] = results.Average(r => r.RequestDurationMilliseconds)
      },
      CodeSample = GetCodeSample("Concurrent")
        };
}

 #endregion

    #region Helper Methods

private string GetCodeSample(string type)
    {
        return type switch
        {
            "BasicGet" => @"
// Basic GET request
var requestUri = new Uri(""https://v2.jokeapi.dev/joke/Programming?safe-mode"");
var result = await _httpClientService.GetAsync<JokeResponse>(requestUri, CancellationToken.None);

if (result.IsSuccess)
{
    var joke = result.Content;
    Console.WriteLine(joke.FullJoke);
}",

            "BasicPost" => @"
// Basic POST request
var requestUri = new Uri(""https://api.example.com/submit"");
var payload = new { joke = ""Why do programmers prefer dark mode?"", category = ""Programming"" };
var result = await _httpClientService.PostAsync<object, Response>(requestUri, payload, CancellationToken.None);",

  "RequestResult" => @"
// Request with full context and correlation tracking
var request = new HttpRequestResult<JokeResponse>
{
    RequestPath = ""https://v2.jokeapi.dev/joke/Programming?safe-mode"",
    RequestMethod = HttpMethod.Get,
    IsDebugEnabled = true
};

var result = await _requestResultService.HttpSendRequestResultAsync(request);

// Access rich context
Console.WriteLine($""CorrelationId: {result.CorrelationId}"");
Console.WriteLine($""Duration: {result.RequestDurationMilliseconds}ms"");
Console.WriteLine($""Called from: {result.CallerMemberName}"");",

            "CustomHeaders" => @"
// Request with custom headers
var request = new HttpRequestResult<JokeResponse>
{
    RequestPath = ""https://v2.jokeapi.dev/joke/Any?safe-mode"",
    RequestMethod = HttpMethod.Get,
    RequestHeaders = new Dictionary<string, string>
    {
        [""X-API-Key""] = ""your-api-key"",
        [""X-Request-Time""] = DateTime.UtcNow.ToString(""O"")
    }
};

var result = await _requestResultService.HttpSendRequestResultAsync(request);",

    "Caching" => @"
// Cached request (needs options.EnableCaching = true in AddHttpClientUtility).
// Only successful (2xx) responses are cached, in HybridCache. Every caller gets its own result,
// and concurrent misses for the same request share one backend call.
var request = new HttpRequestResult<JokeResponse>
{
    RequestPath = ""https://v2.jokeapi.dev/joke/Programming?safe-mode"",
    RequestMethod = HttpMethod.Get,
    CacheDurationMinutes = 5 // Cache for 5 minutes
};

var result = await _requestResultService.HttpSendRequestResultAsync(request);

// Check if response came from cache
var isCacheHit = result.RequestContext.TryGetValue(""CacheHit"", out var hit) && (bool)hit;
Console.WriteLine($""From cache: {isCacheHit}"");",

          "Retry" => @"
// Retries run inside HttpClient (Microsoft.Extensions.Http.Resilience).
// Configure in Program.cs:
// builder.Services.AddHttpClientUtility(options =>
// {
//     options.EnableResilience = true;
//     options.ResilienceOptions.MaxRetryAttempts = 3;
//     options.ResilienceOptions.RetryDelay = TimeSpan.FromSeconds(1);
// });

var request = new HttpRequestResult<JokeResponse>
{
    RequestPath = ""https://v2.jokeapi.dev/joke/Any?safe-mode"",
    RequestMethod = HttpMethod.Get
};

var result = await _requestResultService.HttpSendRequestResultAsync(request);
// Transient failures (5xx, 408, 429, network errors) are retried before you see the result.",

     "Concurrent" => @"
// Concurrent requests
var categories = new[] { ""Programming"", ""Misc"", ""Dark"", ""Pun"" };
var tasks = categories.Select(category =>
{
    var request = new HttpRequestResult<JokeResponse>
    {
        RequestPath = $""https://v2.jokeapi.dev/joke/{category}?safe-mode"",
      RequestMethod = HttpMethod.Get
    };
    return _requestResultService.HttpSendRequestResultAsync(request);
});

var results = await Task.WhenAll(tasks);
var jokes = results.Where(r => r.IsSuccessStatusCode).Select(r => r.ResponseResults).ToList();",

            _ => "// Code sample not available"
        };
    }

    #endregion
}

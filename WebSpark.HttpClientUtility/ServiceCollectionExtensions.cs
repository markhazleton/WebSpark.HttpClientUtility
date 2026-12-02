using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Logging;
using Polly;
using System.Globalization;
using WebSpark.HttpClientUtility.Authentication;
using WebSpark.HttpClientUtility.ClientService;
using WebSpark.HttpClientUtility.BatchExecution;
using WebSpark.HttpClientUtility.RequestResult;
using WebSpark.HttpClientUtility.StringConverter;

namespace WebSpark.HttpClientUtility;

/// <summary>
/// Configuration options for HttpClientUtility services.
/// </summary>
public class HttpClientUtilityOptions
{
    /// <summary>
/// Enable response caching. Default is false.
    /// </summary>
    public bool EnableCaching { get; set; } = false;

    /// <summary>
    /// Adds a retry and circuit-breaker pipeline (Microsoft.Extensions.Http.Resilience) to the
    /// library's <see cref="HttpClient"/>. Default is false.
 /// </summary>
    public bool EnableResilience { get; set; } = false;

    /// <summary>
    /// Enable telemetry tracking for HTTP requests. Default is true.
  /// </summary>
    public bool EnableTelemetry { get; set; } = true;

    /// <summary>
    /// Retry and circuit-breaker settings. Only used if EnableResilience is true.
  /// </summary>
    public HttpRequestResultPollyOptions ResilienceOptions { get; set; } = new()
    {
        MaxRetryAttempts = 3,
        RetryDelay = TimeSpan.FromSeconds(1),
      CircuitBreakerThreshold = 5,
        CircuitBreakerDuration = TimeSpan.FromSeconds(30)
    };

    /// <summary>
    /// Use Newtonsoft.Json for serialization. Default is false (uses System.Text.Json).
    /// </summary>
    public bool UseNewtonsoftJson { get; set; } = false;

    /// <summary>
    /// Enables batch execution orchestration services.
    /// </summary>
    public bool EnableBatchExecution { get; set; } = false;
}

/// <summary>
/// Extension methods for registering HttpClientUtility services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds HttpClientUtility services with default configuration.
    /// This includes basic HTTP client functionality with optional telemetry.
 /// </summary>
    /// <param name="services">The service collection</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddHttpClientUtility(this IServiceCollection services)
    {
        return services.AddHttpClientUtility(options => { });
    }

    /// <summary>
    /// The name of the <see cref="HttpClient"/> the library sends requests through. Call
    /// <c>services.AddHttpClient(ServiceCollectionExtensions.HttpClientName)</c> to configure the same
    /// client from elsewhere; configuration added that way composes with the library's own.
    /// </summary>
    public const string HttpClientName = "WebSparkHttpClient";

    /// <summary>
    /// The name of the resilience pipeline added to <see cref="HttpClientName"/> when
    /// <see cref="HttpClientUtilityOptions.EnableResilience"/> is set.
    /// </summary>
    public const string ResiliencePipelineName = "WebSparkResilience";

    /// <summary>
    /// Adds HttpClientUtility services with custom configuration.
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="configure">Configuration action for options</param>
    /// <returns>The service collection for chaining</returns>
    /// <example>
    /// <code>
    /// services.AddHttpClientUtility(options =>
    /// {
    ///     options.EnableCaching = true;
    ///     options.EnableResilience = true;
    ///     options.ResilienceOptions.MaxRetryAttempts = 5;
    /// });
    /// </code>
    /// </example>
    public static IServiceCollection AddHttpClientUtility(
        this IServiceCollection services,
        Action<HttpClientUtilityOptions> configure)
    {
        return services.AddHttpClientUtility(configure, configureClient: null);
    }

    /// <summary>
    /// Adds HttpClientUtility services with custom configuration and access to the underlying
    /// <see cref="IHttpClientBuilder"/>.
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="configure">Configuration action for options</param>
    /// <param name="configureClient">
    /// Optional configuration of the library's <see cref="HttpClient"/> pipeline. Handlers added here
    /// run inside the library's resilience and authentication handlers, once per attempt.
    /// </param>
    /// <returns>The service collection for chaining</returns>
    /// <example>
    /// <code>
    /// services.AddHttpClientUtility(
    ///     options => options.EnableResilience = true,
    ///     client => client.AddHttpMessageHandler&lt;MyAuditHandler&gt;());
    /// </code>
    /// </example>
    public static IServiceCollection AddHttpClientUtility(
        this IServiceCollection services,
        Action<HttpClientUtilityOptions> configure,
        Action<IHttpClientBuilder>? configureClient)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        var options = new HttpClientUtilityOptions();
        var configuration = TryGetExistingConfiguration(services);

        if (configuration is not null)
        {
            ApplyResilienceOptionsFromConfiguration(configuration, options);
        }

        configure(options);

        // Validate configuration options before proceeding
        ValidateOptions(options);

        // Expose the effective options (after configuration binding and the configure callback).
        services.TryAddSingleton(options);

        services.AddHttpClient();

        // The transport layer: cross-cutting HTTP behavior runs as handlers on the named client, so
        // it sees every attempt and composes with handlers added by the application.
        var clientBuilder = services.AddHttpClient(HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(100));

        // Add the library's handlers once, even if this method is called more than once.
        if (!services.Any(static d => d.ServiceType == typeof(HttpClientPipelineMarker)))
        {
            services.AddSingleton<HttpClientPipelineMarker>();

            // Outermost: resilience (one pipeline per client name, shared across DI scopes).
            if (options.EnableResilience)
            {
                AddResilience(clientBuilder, options.ResilienceOptions);
            }

            // Inside resilience: applied again on every attempt, so retries carry current credentials.
            clientBuilder.AddHttpMessageHandler(static () => new AuthenticationHandler());
        }

        configureClient?.Invoke(clientBuilder);

        // Register IConfiguration if not present (for test scenarios)
        services.TryAddSingleton<IConfiguration>(sp => new ConfigurationBuilder().Build());

        // Register JSON converter
        if (options.UseNewtonsoftJson)
        {
            services.TryAddSingleton<IStringConverter, NewtonsoftJsonStringConverter>();
        }
        else
        {
            services.TryAddSingleton<IStringConverter, SystemJsonStringConverter>();
        }

        // Register base services
        services.TryAddScoped<IHttpClientService, HttpClientService>();

        services.TryAddScoped<HttpRequestResultService>(sp =>
        {
            var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
            var logger = sp.GetRequiredService<ILogger<HttpRequestResultService>>();
            var configuration = sp.GetRequiredService<IConfiguration>();
            return new HttpRequestResultService(logger, configuration, httpClientFactory.CreateClient(HttpClientName));
        });

        if (options.EnableCaching)
        {
            services.AddHybridCache();
        }

        // The result layer: request building and deserialization, wrapped by result-level features.
        services.AddScoped<IHttpRequestResultService>(provider =>
        {
            IHttpRequestResultService service = provider.GetRequiredService<HttpRequestResultService>();

            if (options.EnableCaching)
            {
                service = new HttpRequestResultServiceCache(
                    service,
                    provider.GetRequiredService<ILogger<HttpRequestResultServiceCache>>(),
                    provider.GetRequiredService<HybridCache>());
            }

            // Outermost: total duration, including cache lookups and every resilience attempt.
            if (options.EnableTelemetry)
            {
                service = new HttpRequestResultServiceTelemetry(
                    provider.GetRequiredService<ILogger<HttpRequestResultServiceTelemetry>>(),
                    service);
            }

            return service;
        });

        if (options.EnableBatchExecution)
        {
            services.TryAddScoped<ITemplateSubstitutionService, TemplateSubstitutionService>();
            services.TryAddScoped<IBatchExecutionService, BatchExecutionService>();
            services.TryAddScoped<BatchStatisticsCollector>();
        }

        return services;
    }

    /// <summary>
    /// Adds a retry and circuit-breaker pipeline to the client, mapped from the 2.x option names.
    /// </summary>
    /// <remarks>
    /// Retries use exponential backoff with jitter, starting at <c>RetryDelay</c>, and act on
    /// transient status codes (408, 429, 5xx) as well as network errors and timeouts. The breaker
    /// opens when every one of at least <c>CircuitBreakerThreshold</c> calls in a 30-second window
    /// fails. The underlying strategy requires a threshold of at least 2 and a break of at least
    /// 500 ms, so smaller values are raised to those minimums.
    /// </remarks>
    private static void AddResilience(IHttpClientBuilder clientBuilder, HttpRequestResultPollyOptions resilience)
    {
        var maxRetryAttempts = resilience.MaxRetryAttempts;
        var retryDelay = resilience.RetryDelay;
        var minimumThroughput = Math.Max(2, resilience.CircuitBreakerThreshold);
        var breakDuration = resilience.CircuitBreakerDuration < TimeSpan.FromMilliseconds(500)
            ? TimeSpan.FromMilliseconds(500)
            : resilience.CircuitBreakerDuration;

        clientBuilder.AddResilienceHandler(ResiliencePipelineName, pipeline =>
        {
            if (maxRetryAttempts > 0)
            {
                pipeline.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = maxRetryAttempts,
                    Delay = retryDelay,
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    OnRetry = static args =>
                    {
                        // The same request message is sent again, so the count travels with it
                        // back to the service, which reports it as RequestContext["RetryCount"].
                        RetryTracking.RecordRetry(args.Context.GetRequestMessage());
                        return default;
                    },
                });
            }

            pipeline.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
            {
                FailureRatio = 1.0,
                MinimumThroughput = minimumThroughput,
                SamplingDuration = TimeSpan.FromSeconds(30),
                BreakDuration = breakDuration,
            });
        });
    }

    /// <summary>
    /// Marks that the library's handlers are already on the client, so a second registration call
    /// does not stack a second resilience handler.
    /// </summary>
    private sealed class HttpClientPipelineMarker;

    private static IConfiguration? TryGetExistingConfiguration(IServiceCollection services)
    {
        var descriptor = services.LastOrDefault(static d => d.ServiceType == typeof(IConfiguration));
        return descriptor?.ImplementationInstance as IConfiguration;
    }

    private static void ApplyResilienceOptionsFromConfiguration(
        IConfiguration configuration,
        HttpClientUtilityOptions options)
    {
        var section = configuration.GetSection("HttpRequestResultPollyOptions");
        if (!section.Exists())
        {
            return;
        }

        var resilience = options.ResilienceOptions;

        if (int.TryParse(section["MaxRetryAttempts"], out var maxRetryAttempts))
        {
            resilience.MaxRetryAttempts = maxRetryAttempts;
        }

        if (int.TryParse(section["CircuitBreakerThreshold"], out var circuitBreakerThreshold))
        {
            resilience.CircuitBreakerThreshold = circuitBreakerThreshold;
        }

        var retryDelay = section["RetryDelay"];
        if (!string.IsNullOrWhiteSpace(retryDelay) && TimeSpan.TryParse(retryDelay, out var parsedRetryDelay))
        {
            resilience.RetryDelay = parsedRetryDelay;
        }

        var circuitBreakerDuration = section["CircuitBreakerDuration"];
        if (!string.IsNullOrWhiteSpace(circuitBreakerDuration) && TimeSpan.TryParse(circuitBreakerDuration, out var parsedCircuitBreakerDuration))
        {
            resilience.CircuitBreakerDuration = parsedCircuitBreakerDuration;
        }

        // Legacy compatibility aliases from HttpClientDecoratorPattern.
        if (double.TryParse(
            section["RetryDelaySeconds"],
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var retryDelaySeconds))
        {
            resilience.RetryDelay = TimeSpan.FromSeconds(retryDelaySeconds);
        }

        if (double.TryParse(
            section["CircuitBreakerDurationSeconds"],
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out var circuitBreakerDurationSeconds))
        {
            resilience.CircuitBreakerDuration = TimeSpan.FromSeconds(circuitBreakerDurationSeconds);
        }
    }

    /// <summary>
 /// Adds HttpClientUtility services with caching enabled.
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="cacheDurationMinutes">Default cache duration in minutes</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddHttpClientUtilityWithCaching(
   this IServiceCollection services,
      int cacheDurationMinutes = 5)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddHttpClientUtility(options =>
      {
  options.EnableCaching = true;
            options.EnableTelemetry = true;
     });
    }

    /// <summary>
    /// Adds HttpClientUtility services with resilience (Polly) enabled.
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <param name="maxRetries">Maximum number of retry attempts</param>
    /// <param name="retryDelaySeconds">Delay between retries in seconds</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddHttpClientUtilityWithResilience(
        this IServiceCollection services,
   int maxRetries = 3,
        double retryDelaySeconds = 1)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddHttpClientUtility(options =>
 {
            options.EnableResilience = true;
     options.ResilienceOptions.MaxRetryAttempts = maxRetries;
     options.ResilienceOptions.RetryDelay = TimeSpan.FromSeconds(retryDelaySeconds);
   options.EnableTelemetry = true;
});
    }

    /// <summary>
    /// Adds HttpClientUtility services with both caching and resilience enabled.
    /// </summary>
    /// <param name="services">The service collection</param>
    /// <returns>The service collection for chaining</returns>
    public static IServiceCollection AddHttpClientUtilityWithAllFeatures(
  this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddHttpClientUtility(options =>
  {
     options.EnableCaching = true;
            options.EnableResilience = true;
   options.EnableTelemetry = true;
 });
    }

    /// <summary>
    /// Validates the HttpClientUtilityOptions configuration.
    /// </summary>
    /// <param name="options">The options to validate</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when configuration values are invalid</exception>
    private static void ValidateOptions(HttpClientUtilityOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.EnableResilience)
        {
            var resilience = options.ResilienceOptions;
            ArgumentNullException.ThrowIfNull(resilience, nameof(options.ResilienceOptions));

            if (resilience.MaxRetryAttempts < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(resilience.MaxRetryAttempts),
                    resilience.MaxRetryAttempts,
                    "MaxRetryAttempts must be non-negative.");
            }

            if (resilience.MaxRetryAttempts > 20)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(resilience.MaxRetryAttempts),
                    resilience.MaxRetryAttempts,
                    "MaxRetryAttempts cannot exceed 20 to prevent excessive retry loops.");
            }

            if (resilience.RetryDelay < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(resilience.RetryDelay),
                    resilience.RetryDelay,
                    "RetryDelay must be non-negative.");
            }

            if (resilience.RetryDelay > TimeSpan.FromMinutes(5))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(resilience.RetryDelay),
                    resilience.RetryDelay,
                    "RetryDelay cannot exceed 5 minutes to prevent excessive wait times.");
            }

            if (resilience.CircuitBreakerThreshold <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(resilience.CircuitBreakerThreshold),
                    resilience.CircuitBreakerThreshold,
                    "CircuitBreakerThreshold must be positive.");
            }

            if (resilience.CircuitBreakerDuration < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(resilience.CircuitBreakerDuration),
                    resilience.CircuitBreakerDuration,
                    "CircuitBreakerDuration must be non-negative.");
            }

            if (resilience.CircuitBreakerDuration > TimeSpan.FromHours(1))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(resilience.CircuitBreakerDuration),
                    resilience.CircuitBreakerDuration,
                    "CircuitBreakerDuration cannot exceed 1 hour to prevent prolonged service outages.");
            }
        }
    }
}

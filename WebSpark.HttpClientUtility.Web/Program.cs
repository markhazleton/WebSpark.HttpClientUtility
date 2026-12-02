using WebSpark.HttpClientUtility;
using WebSpark.HttpClientUtility.Crawler;
using WebSpark.HttpClientUtility.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// ========================================
// Configure HttpClientUtility services
// ========================================
// Base package: one registration builds the library's HttpClient pipeline.
// Resilience runs inside HttpClient (retry + circuit breaker), caching uses HybridCache.
builder.Services.AddHttpClientUtility(options =>
{
  options.EnableResilience = true;
  options.EnableCaching = true;
  options.EnableBatchExecution = true;
});

// Crawler package: Web crawling features (requires base package)
builder.Services.AddHttpClientCrawler();
// ========================================

// Register demo services
builder.Services.AddScoped<JokeApiService>();
builder.Services.AddSingleton<BatchExecutionDemoService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

#if NET9_0_OR_GREATER
app.MapStaticAssets();
#else
app.UseStaticFiles();
#endif

app.UseRouting();

app.UseAuthorization();

// Map SignalR hub for crawler progress updates
app.MapHub<CrawlHub>("/crawlHub");

#if NET9_0_OR_GREATER
app.MapControllerRoute(
 name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
#else
app.MapControllerRoute(
    name: "default",
  pattern: "{controller=Home}/{action=Index}/{id?}");
#endif

app.Run();

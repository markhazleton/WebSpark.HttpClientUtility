using Microsoft.AspNetCore.Mvc;

namespace WebSpark.HttpClientUtility.Web.Controllers;

/// <summary>
/// Explains what changed in version 3, why, and the .NET 10 HttpClient practices it follows.
/// </summary>
public class WhatsNewController : Controller
{
    public IActionResult Index()
    {
        ViewData["Title"] = "What's new in v3";
        return View();
    }
}

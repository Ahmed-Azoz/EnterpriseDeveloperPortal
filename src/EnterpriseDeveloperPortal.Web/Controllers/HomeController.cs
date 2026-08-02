using EnterpriseDeveloperPortal.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// Handles the application root and the global error page.
/// </summary>
public class HomeController : Controller
{
    /// <summary>Renders the landing page.</summary>
    public IActionResult Index()
    {
        ViewData["Title"] = "Home";
        return View();
    }

    /// <summary>
    /// Renders the generic error page.
    /// Receives a <c>traceId</c> query-string parameter injected by the structured exception
    /// handler in <c>Program.cs</c>; falls back to <see cref="HttpContext.TraceIdentifier"/> so
    /// the page always shows a correlation ID the user can quote to support.
    /// Never surfaces a stack trace or raw exception message.
    /// </summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var traceId = Request.Query["traceId"].FirstOrDefault()
                      ?? HttpContext.TraceIdentifier;

        return View(new ErrorViewModel { TraceId = traceId });
    }
}

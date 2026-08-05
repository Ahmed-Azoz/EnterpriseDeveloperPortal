using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseDeveloperPortal.Web.Controllers;

/// <summary>
/// Serves the Saved Operations UI page.
/// The page calls the existing <c>/api/saved-operations</c> REST endpoints via JavaScript.
/// </summary>
[Authorize]
[Route("saved-operations")]
public class SavedOperationsPageController : Controller
{
    [HttpGet("")]
    public IActionResult Index()
    {
        ViewData["Title"] = "Saved Operations";
        return View("~/Views/SavedOperations/Index.cshtml");
    }
}

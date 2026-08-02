using Microsoft.AspNetCore.Mvc;

namespace EnterpriseDeveloperPortal.Web.Areas.Admin.Controllers;

[Area("Admin")]
public class HomeController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}

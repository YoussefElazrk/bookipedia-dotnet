using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class HomeController : Controller
{
    [HttpGet("/admin")]
    public IActionResult Index() => RedirectToAction("Index", "Books", new { area = "Admin" });
}

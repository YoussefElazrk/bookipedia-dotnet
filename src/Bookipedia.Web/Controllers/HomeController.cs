using System.Diagnostics;
using Bookipedia.Domain.Catalog;
using Bookipedia.Web.Models;
using Bookipedia.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.Controllers;

public class HomeController : Controller
{
    private readonly ICatalogService _catalog;

    public HomeController(ICatalogService catalog)
    {
        _catalog = catalog;
    }

    [HttpGet("/")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var bestsellers = await _catalog.GetBestSellersAsync(cancellationToken);
        return View(new HomeViewModel { Bestsellers = bestsellers });
    }

    [HttpGet("/about")]
    public IActionResult About() => View();

    [HttpGet("/error/{code:int}")]
    public IActionResult HttpStatus(int code)
    {
        ViewData["StatusCode"] = code;
        Response.StatusCode = code;
        return View("~/Views/Shared/StatusCode.cshtml", code);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}

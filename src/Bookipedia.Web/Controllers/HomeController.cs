using System.Diagnostics;
using Bookipedia.Web.Data;
using Bookipedia.Web.Models;
using Bookipedia.Web.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bookipedia.Web.Controllers;

public class HomeController : Controller
{
    private readonly BookipediaDbContext _db;

    public HomeController(BookipediaDbContext db)
    {
        _db = db;
    }

    [HttpGet("/")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var bestsellers = await _db.Books
            .AsNoTracking()
            .Include(b => b.Category)
            .Where(b => b.IsBestseller)
            .OrderBy(b => b.Id)
            .ToListAsync(cancellationToken);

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

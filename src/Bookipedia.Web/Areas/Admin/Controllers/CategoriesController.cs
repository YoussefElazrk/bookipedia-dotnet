using Bookipedia.Domain.Catalog;
using Bookipedia.Infrastructure.Data;
using Bookipedia.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bookipedia.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly BookipediaDbContext _db;
    private readonly IAdminCatalogService _admin;

    public CategoriesController(BookipediaDbContext db, IAdminCatalogService admin)
    {
        _db = db;
        _admin = admin;
    }

    [HttpGet("/admin/categories")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var categories = await _db.Categories
            .AsNoTracking()
            .Include(c => c.Books)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);

        return View(categories);
    }

    [HttpGet("/admin/categories/create")]
    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost("/admin/categories/create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _admin.CreateCategoryAsync(model.Name, model.Slug, cancellationToken);
        if (!result.Success)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Error!);
            return View(model);
        }

        TempData["AdminMessage"] = $"Category \"{model.Name.Trim()}\" added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/admin/categories/edit/{id:int}")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var category = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        return View(new CategoryFormViewModel { Id = category.Id, Name = category.Name, Slug = category.Slug });
    }

    [HttpPost("/admin/categories/edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _admin.UpdateCategoryAsync(id, model.Name, model.Slug, cancellationToken);
        if (!result.Success)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Error!);
            return View(model);
        }

        TempData["AdminMessage"] = $"Category \"{model.Name.Trim()}\" updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/admin/categories/delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _admin.DeleteCategoryAsync(id, cancellationToken);
        if (!result.Success)
        {
            TempData["AdminError"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        TempData["AdminMessage"] = "Category deleted.";
        return RedirectToAction(nameof(Index));
    }
}

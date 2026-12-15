using Bookipedia.Web.Data;
using Bookipedia.Web.Models.Entities;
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

    public CategoriesController(BookipediaDbContext db)
    {
        _db = db;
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
        if (await _db.Categories.AnyAsync(c => c.Name == model.Name || c.Slug == model.Slug, cancellationToken))
        {
            ModelState.AddModelError(string.Empty, "A category with that name or slug already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        _db.Categories.Add(new Category { Name = model.Name.Trim(), Slug = model.Slug.Trim() });
        await _db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] = $"Category \"{model.Name}\" added.";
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
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        if (await _db.Categories.AnyAsync(c => c.Id != id && (c.Name == model.Name || c.Slug == model.Slug), cancellationToken))
        {
            ModelState.AddModelError(string.Empty, "Another category already uses that name or slug.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        category.Name = model.Name.Trim();
        category.Slug = model.Slug.Trim();
        await _db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] = $"Category \"{category.Name}\" updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("/admin/categories/delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return NotFound();
        }

        if (await _db.Books.AnyAsync(b => b.CategoryId == id, cancellationToken))
        {
            TempData["AdminError"] = "Move or delete the books in that category first.";
            return RedirectToAction(nameof(Index));
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(cancellationToken);

        TempData["AdminMessage"] = $"Category \"{category.Name}\" deleted.";
        return RedirectToAction(nameof(Index));
    }
}

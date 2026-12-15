using Bookipedia.Domain.Catalog;
using Bookipedia.Domain.Entities;
using Bookipedia.Infrastructure.Data;
using Bookipedia.Web.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Bookipedia.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class BooksController : Controller
{
    private const int PageSize = 20;
    private const long MaxCoverBytes = 2 * 1024 * 1024;
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];

    private readonly BookipediaDbContext _db;
    private readonly IAdminCatalogService _admin;
    private readonly IWebHostEnvironment _environment;

    public BooksController(BookipediaDbContext db, IAdminCatalogService admin, IWebHostEnvironment environment)
    {
        _db = db;
        _admin = admin;
        _environment = environment;
    }

    [HttpGet("/admin/books")]
    public async Task<IActionResult> Index(string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        var query = _db.Books.AsNoTracking().Include(b => b.Category).AsQueryable();

        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            var pattern = term.ToLower();
            query = query.Where(b => b.Title.ToLower().Contains(pattern) || b.Author.ToLower().Contains(pattern));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        var currentPage = Math.Clamp(page, 1, totalPages);

        ViewData["Search"] = term;
        ViewData["Page"] = currentPage;
        ViewData["TotalPages"] = totalPages;
        ViewData["TotalCount"] = totalCount;

        var books = await query
            .OrderBy(b => b.Id)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        return View(books);
    }

    [HttpGet("/admin/books/create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
        => View(new BookFormViewModel { Categories = await CategoriesAsync(cancellationToken) });

    [HttpPost("/admin/books/create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookFormViewModel model, CancellationToken cancellationToken)
    {
        var (coverPath, coverError) = await SaveCoverAsync(model.CoverImage, cancellationToken);
        if (coverError is not null)
        {
            ModelState.AddModelError(nameof(model.CoverImage), coverError);
        }

        if (!ModelState.IsValid)
        {
            model.Categories = await CategoriesAsync(cancellationToken);
            return View(model);
        }

        var result = await _admin.CreateBookAsync(ToWriteModel(model, coverPath), cancellationToken);
        if (!result.Success)
        {
            AddError(result);
            model.Categories = await CategoriesAsync(cancellationToken);
            return View(model);
        }

        TempData["AdminMessage"] = $"\"{model.Title.Trim()}\" added to the catalogue.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/admin/books/edit/{id:int}")]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (book is null)
        {
            return NotFound();
        }

        return View(new BookFormViewModel
        {
            Id = book.Id,
            Title = book.Title,
            Author = book.Author,
            Isbn = book.Isbn,
            CategoryId = book.CategoryId,
            Price = book.Price,
            ListPrice = book.ListPrice,
            ShortDescription = book.ShortDescription,
            Description = book.Description,
            Language = book.Language,
            PageCount = book.PageCount,
            PublishedOn = book.PublishedOn,
            Publisher = book.Publisher,
            IsBestseller = book.IsBestseller,
            StockQuantity = book.StockQuantity,
            CoverImagePath = book.CoverImagePath,
            Categories = await CategoriesAsync(cancellationToken)
        });
    }

    [HttpPost("/admin/books/edit/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookFormViewModel model, CancellationToken cancellationToken)
    {
        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (book is null)
        {
            return NotFound();
        }

        var (coverPath, coverError) = await SaveCoverAsync(model.CoverImage, cancellationToken);
        if (coverError is not null)
        {
            ModelState.AddModelError(nameof(model.CoverImage), coverError);
        }

        if (!ModelState.IsValid)
        {
            model.Categories = await CategoriesAsync(cancellationToken);
            model.CoverImagePath = book.CoverImagePath;
            return View(model);
        }

        var result = await _admin.UpdateBookAsync(id, ToWriteModel(model, coverPath), cancellationToken);
        if (!result.Success)
        {
            AddError(result);
            model.Categories = await CategoriesAsync(cancellationToken);
            model.CoverImagePath = book.CoverImagePath;
            return View(model);
        }

        DeleteCoverFile(result.RemovedCoverPath);
        TempData["AdminMessage"] = $"\"{model.Title.Trim()}\" updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("/admin/books/delete/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var book = await _db.Books.AsNoTracking().Include(b => b.Category).FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (book is null)
        {
            return NotFound();
        }

        ViewData["OrderCount"] = await _db.OrderItems.CountAsync(i => i.BookId == id, cancellationToken);
        return View(book);
    }

    [HttpPost("/admin/books/delete/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
    {
        var result = await _admin.DeleteBookAsync(id, cancellationToken);
        if (!result.Success)
        {
            TempData["AdminError"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        DeleteCoverFile(result.RemovedCoverPath);
        TempData["AdminMessage"] = "Book deleted.";
        return RedirectToAction(nameof(Index));
    }

    private Task<List<Category>> CategoriesAsync(CancellationToken cancellationToken)
        => _db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(cancellationToken);

    private static BookWriteModel ToWriteModel(BookFormViewModel model, string? coverPath) => new(
        model.Title,
        model.Author,
        model.Isbn,
        model.CategoryId,
        model.Price,
        model.ListPrice,
        model.ShortDescription,
        model.Description,
        model.Language,
        model.PageCount,
        model.PublishedOn,
        model.Publisher,
        coverPath,
        model.IsBestseller,
        model.StockQuantity);

    private void AddError(AdminResult result)
    {
        if (string.IsNullOrEmpty(result.Field))
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "That change was rejected.");
            return;
        }

        // The domain names its fields (Title, CategoryId); the form has the same names.
        ModelState.AddModelError(result.Field, result.Error!);
    }

    /// <summary>Saves an uploaded cover under wwwroot/img/books and returns its public path.</summary>
    private async Task<(string? Path, string? Error)> SaveCoverAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return (null, null);
        }

        if (file.Length > MaxCoverBytes)
        {
            return (null, "The cover must be 2 MB or smaller.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(extension))
        {
            return (null, "Covers must be .jpg, .png or .webp files.");
        }

        if (!await LooksLikeAnImageAsync(file, cancellationToken))
        {
            return (null, "That file is not a real image. Renaming a file does not make it one.");
        }

        var folder = Path.Combine(_environment.WebRootPath, "img", "books");
        Directory.CreateDirectory(folder);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(folder, fileName);

        await using var stream = System.IO.File.Create(fullPath);
        await file.CopyToAsync(stream, cancellationToken);

        return ($"/img/books/{fileName}", null);
    }

    private static async Task<bool> LooksLikeAnImageAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        if (read < 12)
        {
            return false;
        }

        // JPEG
        if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return true;
        }

        // PNG
        if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
        {
            return true;
        }

        // WebP ("RIFF....WEBP")
        return header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
               && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;
    }

    private void DeleteCoverFile(string? coverPath)
    {
        if (string.IsNullOrWhiteSpace(coverPath) || !coverPath.StartsWith("/img/books/", StringComparison.Ordinal))
        {
            return;
        }

        var fullPath = Path.Combine(_environment.WebRootPath, coverPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }
}

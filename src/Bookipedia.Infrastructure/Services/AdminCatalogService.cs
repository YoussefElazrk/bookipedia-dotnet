using Bookipedia.Domain.Catalog;
using Bookipedia.Domain.Entities;
using Bookipedia.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Bookipedia.Infrastructure.Services;

/// <summary>
/// Write side of the catalogue: the rules an admin change has to respect, in one place.
/// The admin area (forms) and the REST API (JSON) both call this, so a rule like
/// "a book on an order cannot be deleted" cannot drift between the two.
/// </summary>
public class AdminCatalogService : IAdminCatalogService
{
    private readonly BookipediaDbContext _db;

    public AdminCatalogService(BookipediaDbContext db)
    {
        _db = db;
    }

    public async Task<AdminResult> CreateBookAsync(BookWriteModel model, CancellationToken cancellationToken = default)
    {
        var title = model.Title.Trim();
        var author = model.Author.Trim();

        if (await _db.Books.AnyAsync(b => b.Title == title && b.Author == author, cancellationToken))
        {
            return AdminResult.Fail("A book with that title and author already exists.", nameof(BookWriteModel.Title));
        }

        if (!await _db.Categories.AnyAsync(c => c.Id == model.CategoryId, cancellationToken))
        {
            return AdminResult.Fail("Pick a category that exists.", nameof(BookWriteModel.CategoryId));
        }

        var book = new Book();
        Apply(book, model, title, author);

        _db.Books.Add(book);
        await _db.SaveChangesAsync(cancellationToken);

        return AdminResult.Ok(book.Id);
    }

    public async Task<AdminResult> UpdateBookAsync(int id, BookWriteModel model, CancellationToken cancellationToken = default)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (book is null)
        {
            return AdminResult.Fail("That book no longer exists.");
        }

        var title = model.Title.Trim();
        var author = model.Author.Trim();

        if (await _db.Books.AnyAsync(b => b.Id != id && b.Title == title && b.Author == author, cancellationToken))
        {
            return AdminResult.Fail("Another book already uses that title and author.", nameof(BookWriteModel.Title));
        }

        if (!await _db.Categories.AnyAsync(c => c.Id == model.CategoryId, cancellationToken))
        {
            return AdminResult.Fail("Pick a category that exists.", nameof(BookWriteModel.CategoryId));
        }

        var previousCover = book.CoverImagePath;
        Apply(book, model, title, author);

        // Only report the old file when it was actually replaced, so the caller can delete it.
        var replacedCover = model.CoverImagePath is not null && previousCover != model.CoverImagePath
            ? previousCover
            : null;

        await _db.SaveChangesAsync(cancellationToken);
        return AdminResult.Ok(book.Id, replacedCover);
    }

    public async Task<AdminResult> DeleteBookAsync(int id, CancellationToken cancellationToken = default)
    {
        var book = await _db.Books.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (book is null)
        {
            return AdminResult.Fail("That book no longer exists.");
        }

        if (await _db.OrderItems.AnyAsync(i => i.BookId == id, cancellationToken))
        {
            return AdminResult.Fail("That book appears on an existing order, so it cannot be deleted. Set its stock to 0 instead.");
        }

        var cover = book.CoverImagePath;
        _db.Books.Remove(book);
        await _db.SaveChangesAsync(cancellationToken);

        return AdminResult.Ok(id, cover);
    }

    public async Task<AdminResult> CreateCategoryAsync(string name, string slug, CancellationToken cancellationToken = default)
    {
        name = name.Trim();
        slug = slug.Trim();

        if (await _db.Categories.AnyAsync(c => c.Name == name || c.Slug == slug, cancellationToken))
        {
            return AdminResult.Fail("A category with that name or slug already exists.", nameof(Category.Name));
        }

        var category = new Category { Name = name, Slug = slug };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync(cancellationToken);

        return AdminResult.Ok(category.Id);
    }

    public async Task<AdminResult> UpdateCategoryAsync(int id, string name, string slug, CancellationToken cancellationToken = default)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return AdminResult.Fail("That category no longer exists.");
        }

        name = name.Trim();
        slug = slug.Trim();

        if (await _db.Categories.AnyAsync(c => c.Id != id && (c.Name == name || c.Slug == slug), cancellationToken))
        {
            return AdminResult.Fail("Another category already uses that name or slug.", nameof(Category.Name));
        }

        category.Name = name;
        category.Slug = slug;
        await _db.SaveChangesAsync(cancellationToken);

        return AdminResult.Ok(category.Id);
    }

    public async Task<AdminResult> DeleteCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return AdminResult.Fail("That category no longer exists.");
        }

        if (await _db.Books.AnyAsync(b => b.CategoryId == id, cancellationToken))
        {
            return AdminResult.Fail("Move or delete the books in that category first.");
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync(cancellationToken);

        return AdminResult.Ok(id);
    }

    private static void Apply(Book book, BookWriteModel model, string title, string author)
    {
        book.Title = title;
        book.Author = author;
        book.Isbn = model.Isbn;
        book.CategoryId = model.CategoryId;
        book.Price = model.Price;
        book.ListPrice = model.ListPrice;
        book.ShortDescription = model.ShortDescription.Trim();
        book.Description = model.Description;
        book.Language = model.Language;
        book.PageCount = model.PageCount;
        book.PublishedOn = model.PublishedOn;
        book.Publisher = model.Publisher;
        book.IsBestseller = model.IsBestseller;
        book.StockQuantity = model.StockQuantity;

        if (model.CoverImagePath is not null)
        {
            book.CoverImagePath = model.CoverImagePath;
        }
    }
}

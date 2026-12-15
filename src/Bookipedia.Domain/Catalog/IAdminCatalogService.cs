namespace Bookipedia.Domain.Catalog;

/// <summary>Every field an admin can change on a book. Cover images are uploaded by the web layer.</summary>
public sealed record BookWriteModel(
    string Title,
    string Author,
    string? Isbn,
    int CategoryId,
    decimal Price,
    decimal? ListPrice,
    string ShortDescription,
    string Description,
    string? Language,
    int? PageCount,
    DateOnly? PublishedOn,
    string? Publisher,
    string? CoverImagePath,
    bool IsBestseller,
    int StockQuantity);

/// <summary>
/// Result of an admin write. <see cref="Field"/> names the form field the error belongs to,
/// so a controller can attach it to the right input instead of showing it at the top.
/// </summary>
public sealed record AdminResult(bool Success, string? Error, string? Field, int? Id, string? RemovedCoverPath)
{
    public static AdminResult Ok(int id, string? removedCoverPath = null) => new(true, null, null, id, removedCoverPath);

    public static AdminResult Fail(string error, string? field = null) => new(false, error, field, null, null);
}

public interface IAdminCatalogService
{
    Task<AdminResult> CreateBookAsync(BookWriteModel model, CancellationToken cancellationToken = default);

    Task<AdminResult> UpdateBookAsync(int id, BookWriteModel model, CancellationToken cancellationToken = default);

    /// <summary>Deletes a book. Refuses when the book already appears on an order.</summary>
    Task<AdminResult> DeleteBookAsync(int id, CancellationToken cancellationToken = default);

    Task<AdminResult> CreateCategoryAsync(string name, string slug, CancellationToken cancellationToken = default);

    Task<AdminResult> UpdateCategoryAsync(int id, string name, string slug, CancellationToken cancellationToken = default);

    Task<AdminResult> DeleteCategoryAsync(int id, CancellationToken cancellationToken = default);
}

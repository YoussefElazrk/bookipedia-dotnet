using Bookipedia.Domain.Entities;

namespace Bookipedia.Domain.Catalog;

/// <summary>Read side of the catalogue. Shared by the MVC site and the REST API.</summary>
public interface ICatalogService
{
    Task<PagedResult<Book>> SearchAsync(CatalogQuery query, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Book>> GetBestSellersAsync(CancellationToken cancellationToken = default);

    Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategorySummary>> GetCategoriesAsync(CancellationToken cancellationToken = default);
}

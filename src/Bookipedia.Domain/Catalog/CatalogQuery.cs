using Bookipedia.Domain.Entities;

namespace Bookipedia.Domain.Catalog;

public enum CatalogSort
{
    Title = 0,
    PriceLowToHigh = 1,
    PriceHighToLow = 2,
    Newest = 3
}

/// <summary>
/// Everything the catalogue can be filtered, sorted and paged by. The MVC site and the
/// REST API both send one of these to the same query code.
/// </summary>
public sealed record CatalogQuery(
    string? Search = null,
    string? CategorySlug = null,
    int Page = 1,
    int PageSize = 10,
    CatalogSort Sort = CatalogSort.Title);

/// <summary>One page of results plus the numbers a pager needs.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)Math.Max(1, PageSize)));

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < TotalPages;

    public int FirstItemNumber => TotalCount == 0 ? 0 : ((Page - 1) * PageSize) + 1;

    public int LastItemNumber => Math.Min(Page * PageSize, TotalCount);

    public static PagedResult<T> Empty(int pageSize) => new(Array.Empty<T>(), 1, pageSize, 0);
}

public sealed record CategorySummary(Category Category, int BookCount);

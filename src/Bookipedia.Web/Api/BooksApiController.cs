using Bookipedia.Domain.Catalog;
using Bookipedia.Web.Models.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.Api;

/// <summary>Public catalogue endpoints. No sign-in needed.</summary>
[ApiController]
[Route("api/v1/books")]
[Tags("Books")]
public class BooksApiController : ApiControllerBase
{
    private readonly ICatalogService _catalog;

    public BooksApiController(ICatalogService catalog)
    {
        _catalog = catalog;
    }

    /// <summary>Lists books with optional search, category filter, sorting and paging.</summary>
    /// <param name="search">Matches the title or the author, case-insensitively.</param>
    /// <param name="category">Category slug, such as "self-help".</param>
    /// <param name="page">Page number, 1-based. Out-of-range values are clamped.</param>
    /// <param name="pageSize">Items per page, 1 to 50.</param>
    /// <param name="sort">title (default), price-asc, price-desc or newest.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<BookDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<BookDto>>> List(
        string? search = null,
        string? category = null,
        int page = 1,
        int pageSize = 10,
        CatalogSort sort = CatalogSort.Title,
        CancellationToken cancellationToken = default)
    {
        var result = await _catalog.SearchAsync(new CatalogQuery(search, category, page, pageSize, sort), cancellationToken);
        return Ok(PagedResponse<BookDto>.From(result, BookDto.From));
    }

    /// <summary>One book with its full description.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookDto>> Get(int id, CancellationToken cancellationToken)
    {
        var book = await _catalog.GetByIdAsync(id, cancellationToken);
        if (book is null)
        {
            return ApiProblem(StatusCodes.Status404NotFound, "Book not found", $"No book with id {id}.");
        }

        return Ok(BookDto.From(book));
    }

    /// <summary>The best-seller shelf.</summary>
    [HttpGet("best-sellers")]
    [ProducesResponseType(typeof(IReadOnlyList<BookDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BookDto>>> BestSellers(CancellationToken cancellationToken)
    {
        var books = await _catalog.GetBestSellersAsync(cancellationToken);
        return Ok(books.Select(BookDto.From).ToList());
    }
}

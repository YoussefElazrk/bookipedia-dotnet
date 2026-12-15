using Bookipedia.Domain.Catalog;
using Bookipedia.Web.Auth;
using Bookipedia.Web.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.Api;

/// <summary>
/// The same admin rules the /admin pages enforce, over JSON. Both call
/// <see cref="IAdminCatalogService"/>, so the duplicate-title check and the
/// "cannot delete a book that is on an order" rule exist once.
/// </summary>
[ApiController]
[Route("api/v1/admin/books")]
[Tags("Admin: books")]
[Authorize(Roles = "Admin", AuthenticationSchemes = AuthSchemes.CookieOrBearer)]
public class AdminBooksApiController : ApiControllerBase
{
    private readonly IAdminCatalogService _admin;
    private readonly ICatalogService _catalog;

    public AdminBooksApiController(IAdminCatalogService admin, ICatalogService catalog)
    {
        _admin = admin;
        _catalog = catalog;
    }

    /// <summary>Creates a book. Cover images are uploaded through the /admin pages.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<BookDto>> Create(BookWriteRequest request, CancellationToken cancellationToken)
    {
        var result = await _admin.CreateBookAsync(request.ToModel(), cancellationToken);
        if (!result.Success || result.Id is null)
        {
            return ValidationProblemFor(result);
        }

        var book = await _catalog.GetByIdAsync(result.Id.Value, cancellationToken);
        return CreatedAtAction("Get", "BooksApi", new { id = result.Id.Value }, book is null ? null : BookDto.From(book));
    }

    /// <summary>Updates every editable field of a book.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(BookDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<BookDto>> Update(int id, BookWriteRequest request, CancellationToken cancellationToken)
    {
        var result = await _admin.UpdateBookAsync(id, request.ToModel(), cancellationToken);
        if (!result.Success)
        {
            return ValidationProblemFor(result);
        }

        var book = await _catalog.GetByIdAsync(id, cancellationToken);
        return book is null
            ? ApiProblem(StatusCodes.Status404NotFound, "Book not found")
            : Ok(BookDto.From(book));
    }

    /// <summary>Deletes a book, unless it already appears on an order.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _admin.DeleteBookAsync(id, cancellationToken);
        if (!result.Success)
        {
            return ValidationProblemFor(result);
        }

        return NoContent();
    }

    private ActionResult ValidationProblemFor(AdminResult result)
    {
        if (result.Error is not null && result.Error.Contains("no longer exists", StringComparison.OrdinalIgnoreCase))
        {
            return ApiProblem(StatusCodes.Status404NotFound, "Book not found", result.Error);
        }

        ModelState.AddModelError(result.Field ?? string.Empty, result.Error ?? "That change was rejected.");
        return ApiValidationProblem();
    }
}

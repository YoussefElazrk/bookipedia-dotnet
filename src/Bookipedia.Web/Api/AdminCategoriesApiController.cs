using Bookipedia.Domain.Catalog;
using Bookipedia.Web.Auth;
using Bookipedia.Web.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.Api;

[ApiController]
[Route("api/v1/admin/categories")]
[Tags("Admin: categories")]
[Authorize(Roles = "Admin", AuthenticationSchemes = AuthSchemes.CookieOrBearer)]
public class AdminCategoriesApiController : ApiControllerBase
{
    private readonly IAdminCatalogService _admin;
    private readonly ICatalogService _catalog;

    public AdminCategoriesApiController(IAdminCatalogService admin, ICatalogService catalog)
    {
        _admin = admin;
        _catalog = catalog;
    }

    /// <summary>Creates a category.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(CategoryDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<CategoryDto>> Create(CategoryWriteRequest request, CancellationToken cancellationToken)
    {
        var result = await _admin.CreateCategoryAsync(request.Name, request.Slug, cancellationToken);
        if (!result.Success || result.Id is null)
        {
            ModelState.AddModelError(result.Field ?? string.Empty, result.Error ?? "That category was rejected.");
            return ApiValidationProblem();
        }

        var categories = await _catalog.GetCategoriesAsync(cancellationToken);
        var created = categories.FirstOrDefault(c => c.Category.Id == result.Id.Value);

        return created is null
            ? ApiProblem(StatusCodes.Status500InternalServerError, "Category created but not readable")
            : Created($"/api/v1/categories", CategoryDto.From(created));
    }

    /// <summary>Renames a category or changes its slug.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Update(int id, CategoryWriteRequest request, CancellationToken cancellationToken)
    {
        var result = await _admin.UpdateCategoryAsync(id, request.Name, request.Slug, cancellationToken);
        if (!result.Success)
        {
            if (result.Error is not null && result.Error.Contains("no longer exists", StringComparison.OrdinalIgnoreCase))
            {
                return ApiProblem(StatusCodes.Status404NotFound, "Category not found", result.Error);
            }

            ModelState.AddModelError(result.Field ?? string.Empty, result.Error ?? "That change was rejected.");
            return ApiValidationProblem();
        }

        return NoContent();
    }

    /// <summary>Deletes a category. Refused while books still point at it.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var result = await _admin.DeleteCategoryAsync(id, cancellationToken);
        if (!result.Success)
        {
            if (result.Error is not null && result.Error.Contains("no longer exists", StringComparison.OrdinalIgnoreCase))
            {
                return ApiProblem(StatusCodes.Status404NotFound, "Category not found", result.Error);
            }

            return ApiProblem(StatusCodes.Status400BadRequest, "Could not delete that category", result.Error);
        }

        return NoContent();
    }
}

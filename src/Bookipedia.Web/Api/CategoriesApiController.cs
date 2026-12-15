using Bookipedia.Domain.Catalog;
using Bookipedia.Web.Models.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.Api;

[ApiController]
[Route("api/v1/categories")]
[Tags("Categories")]
public class CategoriesApiController : ApiControllerBase
{
    private readonly ICatalogService _catalog;

    public CategoriesApiController(ICatalogService catalog)
    {
        _catalog = catalog;
    }

    /// <summary>Every category with how many books it holds.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryDto>>> List(CancellationToken cancellationToken)
    {
        var categories = await _catalog.GetCategoriesAsync(cancellationToken);
        return Ok(categories.Select(CategoryDto.From).ToList());
    }
}

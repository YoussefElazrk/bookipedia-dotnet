using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.Api;

/// <summary>
/// Shared plumbing for the API controllers: who is signed in, and how an error leaves
/// the building. RFC 7807 problem documents use their own media type, and ASP.NET Core
/// only sets it automatically for its own validation responses, so the helpers below do it.
/// </summary>
public abstract class ApiControllerBase : ControllerBase
{
    protected string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The request is authenticated but carries no user id claim.");

    protected ActionResult ApiProblem(int statusCode, string title, string? detail = null)
        => new ObjectResult(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = HttpContext.Request.Path
        })
        {
            StatusCode = statusCode,
            ContentTypes = { "application/problem+json" }
        };

    protected ActionResult ApiValidationProblem()
        => new ObjectResult(new ValidationProblemDetails(ModelState) { Status = StatusCodes.Status400BadRequest })
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { "application/problem+json" }
        };
}

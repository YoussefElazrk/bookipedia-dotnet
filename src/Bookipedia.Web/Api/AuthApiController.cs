using Bookipedia.Infrastructure.Identity;
using Bookipedia.Web.Auth;
using Bookipedia.Web.Models.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Bookipedia.Web.Api;

[ApiController]
[Route("api/v1/auth")]
[Tags("Authentication")]
public class AuthApiController : ApiControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly JwtTokenService _tokens;
    private readonly JwtSettings _settings;

    public AuthApiController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        JwtTokenService tokens,
        JwtSettings settings)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokens = tokens;
        _settings = settings;
    }

    /// <summary>
    /// Exchanges an email and password for a bearer token. Send it as
    /// <c>Authorization: Bearer &lt;token&gt;</c> on the cart and order endpoints.
    /// </summary>
    [HttpPost("token")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<TokenResponse>> CreateToken(TokenRequest request, CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);

        // Unknown email and wrong password answer the same way, exactly like the sign-in page.
        if (user is null)
        {
            return ApiProblem(StatusCodes.Status401Unauthorized, "Invalid credentials", "Email or password is incorrect.");
        }

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

        if (result.IsLockedOut)
        {
            return ApiProblem(StatusCodes.Status401Unauthorized, "Account locked", "Too many failed attempts. Try again in a few minutes.");
        }

        if (!result.Succeeded)
        {
            return ApiProblem(StatusCodes.Status401Unauthorized, "Invalid credentials", "Email or password is incorrect.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var token = _tokens.Create(user, roles);

        return Ok(new TokenResponse(token.AccessToken, "Bearer", _settings.LifetimeMinutes * 60, token.ExpiresAtUtc));
    }

    /// <summary>Who the current token (or cookie) belongs to.</summary>
    [HttpGet("me")]
    [Authorize(AuthenticationSchemes = AuthSchemes.CookieOrBearer)]
    [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<ProfileDto>> Me()
    {
        var user = await _userManager.FindByIdAsync(CurrentUserId);
        if (user is null)
        {
            return ApiProblem(StatusCodes.Status401Unauthorized, "Unknown account");
        }

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(new ProfileDto(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            user.PhoneNumber,
            user.Address,
            user.City,
            user.PostalCode,
            roles.ToList()));
    }
}

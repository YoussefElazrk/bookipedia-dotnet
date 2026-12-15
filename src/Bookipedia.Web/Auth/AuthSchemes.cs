using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Bookipedia.Web.Auth;

/// <summary>
/// The API accepts either the browser cookie or a bearer token, so one set of endpoints
/// serves the MVC pages' fetch calls and a phone app alike.
/// The cookie name is the literal Identity uses; IdentityConstants.ApplicationScheme is a
/// field rather than a constant, so it cannot be used in an attribute.
/// </summary>
public static class AuthSchemes
{
    public const string Cookie = "Identity.Application";

    public const string Bearer = JwtBearerDefaults.AuthenticationScheme;

    public const string CookieOrBearer = Cookie + "," + Bearer;
}

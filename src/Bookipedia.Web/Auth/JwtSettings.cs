namespace Bookipedia.Web.Auth;

/// <summary>
/// Settings for the bearer tokens the REST API hands out. Bound from the "Jwt" configuration
/// section; the signing key is never stored in the repository (user-secrets, environment variable
/// or the container's environment).
/// </summary>
public sealed class JwtSettings
{
    public string Issuer { get; set; } = "Bookipedia";

    public string Audience { get; set; } = "Bookipedia.Api";

    /// <summary>Base64 or plain text secret. Must be at least 32 characters for HS256.</summary>
    public string Key { get; set; } = string.Empty;

    public int LifetimeMinutes { get; set; } = 120;
}

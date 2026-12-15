using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Bookipedia.Infrastructure;
using Bookipedia.Infrastructure.Data.Seed;
using Bookipedia.Web.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Everything that talks to the database, Identity or the domain services lives in
// Bookipedia.Infrastructure; this file only composes them for the web host.
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/account/login";
    options.LogoutPath = "/account/logout";
    options.AccessDeniedPath = "/account/access-denied";
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;

    // A browser gets a redirect to the sign-in page; an API client gets the status code
    // it can actually handle. Without this the API answers 302 and every client breaks.
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// ---- Bearer tokens for API clients -------------------------------------------------------
var jwtSettings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();
var ephemeralKey = false;

if (string.IsNullOrWhiteSpace(jwtSettings.Key))
{
    var allowed = builder.Environment.IsDevelopment()
                  || builder.Configuration.GetValue<bool>("Jwt:AllowEphemeralKey");

    if (!allowed)
    {
        throw new InvalidOperationException(
            "Jwt:Key is not configured. Set it with 'dotnet user-secrets set \"Jwt:Key\" \"<32+ characters>\"' " +
            "or the Jwt__Key environment variable before running in this environment.");
    }

    jwtSettings.Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
    ephemeralKey = true;
}

builder.Services.AddSingleton(jwtSettings);
builder.Services.AddSingleton<JwtTokenService>();

builder.Services
    .AddAuthentication()
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.NameIdentifier
        };
    });

builder.Services.AddControllersWithViews();
builder.Services.AddProblemDetails();
builder.Services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");

// The OpenAPI document at /openapi/v1.json, and a UI for it at /api/docs.
builder.Services.AddOpenApi();

var app = builder.Build();

if (ephemeralKey)
{
    app.Logger.LogWarning(
        "Jwt:Key was not configured, so a random key was generated for this process. " +
        "API tokens stop working when the app restarts. Set Jwt:Key to keep them.");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// The HTML error pages are for the MVC site. An API client gets the status code and a
// problem document instead of a 404 page it cannot read (and a re-executed POST would
// come back as 405, which is exactly the kind of bug this line prevents).
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api"),
    branch => branch.UseStatusCodePagesWithReExecute("/error/{0}"));
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapControllers();
app.MapOpenApi();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Bookipedia API v1");
    options.RoutePrefix = "api/docs";
    options.DocumentTitle = "Bookipedia API";
});

await DbInitializer.InitialiseAsync(app.Services, app.Logger);

app.Run();

/// <summary>Exposed so the integration tests can host the real pipeline.</summary>
public partial class Program;

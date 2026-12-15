using Microsoft.AspNetCore.Hosting;
using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Bookipedia.Tests;

/// <summary>
/// Boots the real pipeline (routing, Identity, EF Core, seeding) against a throwaway SQLite file.
/// </summary>
public class StorefrontTests : IClassFixture<StorefrontTests.StorefrontFactory>
{
    private readonly StorefrontFactory _factory;

    public StorefrontTests(StorefrontFactory factory)
    {
        _factory = factory;
    }

    public sealed class StorefrontFactory : WebApplicationFactory<Program>
    {
        private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"bookipedia-tests-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_databasePath}");
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (!disposing)
            {
                return;
            }

            try
            {
                File.Delete(_databasePath);
            }
            catch (IOException)
            {
                // A file lock from SQLite is harmless in a test run.
            }
        }
    }

    private HttpClient Client(bool followRedirects = true)
        => _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = followRedirects });

    [Fact]
    public async Task HomePage_ListsTheBestSellerShelf()
    {
        var response = await Client().GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Best sellers", html);
        Assert.Contains("The Power of Habit", html);
    }

    [Fact]
    public async Task Catalog_ClampsAPageNumberBelowOne()
    {
        var html = await Client().GetStringAsync("/books?page=0");

        Assert.Contains("showing 1-10 out of 20 results", html);
    }

    [Fact]
    public async Task Catalog_ClampsAPageNumberPastTheEnd()
    {
        var html = await Client().GetStringAsync("/books?page=999");

        Assert.Contains("showing 11-20 out of 20 results", html);
    }

    [Fact]
    public async Task Search_IsParameterised()
    {
        var html = await Client().GetStringAsync("/books?search=%27%3B%20DROP%20TABLE%20Books%3B--");

        Assert.Contains("showing 0-0 out of 0 results", html);
        Assert.Contains("The Power of Habit", await Client().GetStringAsync("/books?search=habit"));
    }

    [Fact]
    public async Task UnknownBook_Returns404()
    {
        var response = await Client().GetAsync("/books/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Cart_RedirectsAnonymousVisitorsToLogin()
    {
        var response = await Client(followRedirects: false).GetAsync("/cart");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/account/login", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task AdminArea_RedirectsAnonymousVisitorsToLogin()
    {
        var response = await Client(followRedirects: false).GetAsync("/admin/books");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/account/login", response.Headers.Location!.ToString());
    }
}

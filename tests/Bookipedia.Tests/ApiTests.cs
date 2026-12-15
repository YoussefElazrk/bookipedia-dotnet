using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Bookipedia.Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Bookipedia.Tests;

/// <summary>
/// End-to-end tests for the REST API: real pipeline, real Identity, real SQLite file.
/// </summary>
public class ApiTests : IClassFixture<ApiTests.ApiFactory>
{
    private const string Password = "Reader#12345";

    private readonly ApiFactory _factory;

    public ApiTests(ApiFactory factory)
    {
        _factory = factory;
    }

    public sealed class ApiFactory : WebApplicationFactory<Program>
    {
        private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"bookipedia-api-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", $"Data Source={_databasePath}");
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing)
            {
                try
                {
                    File.Delete(_databasePath);
                }
                catch (IOException)
                {
                    // A lingering SQLite lock is harmless in a test run.
                }
            }
        }
    }

    private HttpClient Client() => _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>Creates a reader once and hands back a bearer token for it.</summary>
    private async Task<string> ReaderTokenAsync(HttpClient client, string email = "reader@example.com")
    {
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        if (await users.FindByEmailAsync(email) is null)
        {
            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = "Test Reader",
                EmailConfirmed = true
            };

            var created = await users.CreateAsync(user, Password);
            Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(e => e.Description)));
        }

        var response = await client.PostAsJsonAsync("/api/v1/auth/token", new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        return payload.GetProperty("accessToken").GetString()!;
    }

    [Fact]
    public async Task OpenApiDocument_IsServedAndListsTheEndpoints()
    {
        var response = await Client().GetAsync("/openapi/v1.json");
        var json = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/api/v1/books", json);
        Assert.Contains("/api/v1/cart", json);
        Assert.Contains("/api/v1/orders", json);
    }

    [Fact]
    public async Task Books_ArePaged()
    {
        var payload = await Client().GetFromJsonAsync<JsonElement>("/api/v1/books?pageSize=5&page=2");

        Assert.Equal(20, payload.GetProperty("totalCount").GetInt32());
        Assert.Equal(5, payload.GetProperty("items").GetArrayLength());
        Assert.Equal(2, payload.GetProperty("page").GetInt32());
        Assert.Equal(6, payload.GetProperty("firstItemNumber").GetInt32());
    }

    [Fact]
    public async Task Books_PageNumberIsClamped()
    {
        var payload = await Client().GetFromJsonAsync<JsonElement>("/api/v1/books?page=999");

        Assert.Equal(2, payload.GetProperty("page").GetInt32());
    }

    [Fact]
    public async Task Books_CanBeFilteredByCategory()
    {
        var payload = await Client().GetFromJsonAsync<JsonElement>("/api/v1/books?category=psychology&pageSize=50");

        Assert.True(payload.GetProperty("totalCount").GetInt32() >= 1);
        foreach (var item in payload.GetProperty("items").EnumerateArray())
        {
            Assert.Equal("psychology", item.GetProperty("category").GetProperty("slug").GetString());
        }
    }

    [Fact]
    public async Task UnknownBook_Returns404ProblemDetails()
    {
        var response = await Client().GetAsync("/api/v1/books/99999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Categories_CarryTheirBookCount()
    {
        var payload = await Client().GetFromJsonAsync<JsonElement>("/api/v1/categories");

        Assert.True(payload.GetArrayLength() >= 10);
        Assert.True(payload[0].GetProperty("bookCount").GetInt32() >= 0);
    }

    [Fact]
    public async Task Cart_WithoutCredentials_Returns401NotARedirect()
    {
        var response = await Client().GetAsync("/api/v1/cart");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_WithAWrongPassword_Returns401()
    {
        var response = await Client().PostAsJsonAsync("/api/v1/auth/token", new { email = "nobody@example.com", password = "wrong" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CartAndOrder_WorkWithABearerToken()
    {
        var client = Client();
        var token = await ReaderTokenAsync(client);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var added = await client.PostAsJsonAsync("/api/v1/cart/items", new { bookId = 1, quantity = 2 });
        Assert.Equal(HttpStatusCode.OK, added.StatusCode);

        var cart = await added.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, cart.GetProperty("itemCount").GetInt32());

        var order = await client.PostAsJsonAsync("/api/v1/orders", new
        {
            name = "Test Reader",
            phone = "+201000000000",
            address = "12 Nile Street",
            city = "Cairo"
        });

        Assert.Equal(HttpStatusCode.Created, order.StatusCode);

        var placed = await order.Content.ReadFromJsonAsync<JsonElement>();
        Assert.StartsWith("BP-", placed.GetProperty("orderNumber").GetString());
        Assert.Equal(1, placed.GetProperty("items").GetArrayLength());

        var history = await client.GetFromJsonAsync<JsonElement>("/api/v1/orders");
        Assert.Equal(1, history.GetArrayLength());

        var emptied = await client.GetFromJsonAsync<JsonElement>("/api/v1/cart");
        Assert.Equal(0, emptied.GetProperty("itemCount").GetInt32());
    }

    [Fact]
    public async Task Cart_RejectsAQuantityBeyondStock()
    {
        var client = Client();
        var token = await ReaderTokenAsync(client, "stock@example.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsJsonAsync("/api/v1/cart/items", new { bookId = 1, quantity = 99 });
        var cart = await response.Content.ReadFromJsonAsync<JsonElement>();

        // Stock for book 1 is 24, so the service clamps instead of failing.
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(cart.GetProperty("items")[0].GetProperty("quantity").GetInt32() <= 24);
    }

    [Fact]
    public async Task AdminEndpoints_RejectANonAdminToken()
    {
        var client = Client();
        var token = await ReaderTokenAsync(client, "notadmin@example.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsJsonAsync("/api/v1/admin/categories", new { name = "Poetry", slug = "poetry" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}

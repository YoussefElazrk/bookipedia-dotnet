# How Bookipedia is built

This page explains the shape of the code: which project holds what, why the line is drawn
there, and how a request travels through it. Read it once before you change anything; it is
the map you will use in an interview when someone asks "walk me through your project".

## The three projects

| Project | Holds | May reference |
|---|---|---|
| `Bookipedia.Domain` | The entities, the rules that need no database, and the interfaces the rest of the app uses | nothing |
| `Bookipedia.Infrastructure` | EF Core (DbContext, configurations, migrations, seed), ASP.NET Core Identity, and the classes that implement the domain interfaces | Domain |
| `Bookipedia.Web` | Controllers, Razor views, the REST API, the composition root (`Program.cs`), CSS, JS, images | Domain, Infrastructure |
| `tests/Bookipedia.Tests` | Unit tests for the rules, integration tests over the real pipeline | all three |

Dependencies only point one way:

```
Web  --->  Infrastructure  --->  Domain
```

Nothing in `Domain` knows that a database, a web server or a JSON API exists. That is the
whole point: you can test the money rules in milliseconds, and swapping SQLite for SQL Server
touches one file in `Infrastructure`.

## What each project owns

### Bookipedia.Domain

- `Entities/` — `Book`, `Category`, `CartItem`, `WishlistItem`, `Order`, `OrderItem`.
- `Carting/` — `CartLine` (one row of a cart), `CartTotals` (the arithmetic), `ICartService`.
- `Ordering/` — `CheckoutInput`, `OrderResult`, `IOrderService`.
- `Catalog/` — `CatalogQuery`, `PagedResult<T>`, `ICatalogService`, `BookWriteModel`,
  `IAdminCatalogService`, `AdminResult`.
- `StoreSettings.cs` — the shipping cost, the free-shipping threshold, the per-line cap.

`CartTotals.Calculate(lines, settings)` is the best example of a domain rule: it takes lines
and settings, returns money, and touches nothing else. No database, no HTTP, no logging. That
is why `CartTotalsTests` can check rounding and the free-shipping edge without any setup.

`OrderItem` stores `TitleSnapshot` and `UnitPrice` on purpose. An order is a record of what
happened, so editing a book's price tomorrow must not rewrite last month's invoice.

### Bookipedia.Infrastructure

- `Data/BookipediaDbContext.cs` — the EF Core context, `IdentityDbContext<ApplicationUser>`.
- `Data/Configurations/` — one `IEntityTypeConfiguration<T>` per entity: decimal precision,
  unique indexes, delete behaviour.
- `Data/Migrations/` — the schema history. This is the only place that knows SQLite.
- `Data/Seed/DbInitializer.cs` — creates the database, seeds the catalogue, creates roles and
  the optional admin account. It is idempotent: running it twice changes nothing.
- `Identity/ApplicationUser.cs` — the user entity: Identity's columns plus `FullName`,
  `Address`, `City`, `PostalCode`.
- `Services/` — `CartService`, `OrderService`, `CatalogService`, `AdminCatalogService`.
- `DependencyInjection.cs` — `AddInfrastructure(configuration)`: one call that registers the
  database, Identity and every service.

### Bookipedia.Web

- `Program.cs` — the composition root. It calls `AddInfrastructure`, configures the cookie,
  the bearer tokens, the OpenAPI document and the middleware order, then starts the app.
- `Controllers/` — the MVC pages. They are thin: read the request, call a domain interface,
  build a view model.
- `Areas/Admin/` — the role-gated pages for books, categories and orders.
- `Api/` — the REST API (`/api/v1/...`) and its controllers.
- `Models/ViewModels/` — what a Razor view needs. `Models/Dtos/` — what the API returns.
  Two different shapes on purpose: a view wants formatted money, an API wants a number.
- `Auth/` — `JwtSettings`, `JwtTokenService`, `AuthSchemes`.
- `Views/`, `wwwroot/` — Razor views, the Figma CSS, `app.css`, `responsive.css`, `app.js`.

## Two walks through the code

**A page: `/books?search=habit&page=2`**

1. Routing sends the request to `BooksController.Index`.
2. The controller builds a `CatalogQuery` and calls `ICatalogService.SearchAsync`.
3. `CatalogService` (Infrastructure) filters, counts, clamps the page and runs `Skip/Take`.
4. The controller puts the result into `CatalogViewModel` and returns a view.
5. Razor renders `_BookCard` for each book; `StoreSettings.FormatPrice` formats the money.

**The API: `POST /api/v1/cart/items` with `Authorization: Bearer <token>`**

1. The JWT bearer handler validates the token and builds the user's `ClaimsPrincipal`.
2. `CartApiController.AddItem` calls `ICartService.AddAsync` — the same service the cart page uses.
3. `CartService` clamps the quantity to the stock and the per-line cap, then saves.
4. The controller maps the lines and totals to `CartDto` and returns JSON.

Because both surfaces call the same service, a rule can never be true on the website and false
in the API. If you change the stock clamp, both change together. That is the reason the layers
exist, and it is the answer to "why not just put everything in one project?".

## Two doors, one identity

- **The browser** signs in with a cookie (ASP.NET Core Identity). Forms post with an
  antiforgery token.
- **An app or a script** posts its email and password to `/api/v1/auth/token` and gets a
  signed JWT, then sends `Authorization: Bearer <token>`.

API controllers accept either: `[Authorize(AuthenticationSchemes = AuthSchemes.CookieOrBearer)]`.
The cookie handler is configured to answer `/api` requests with `401` and `403` instead of
redirecting to the sign-in page, because a redirect makes no sense to a mobile app.

The signing key is never in the repository. Locally it comes from user-secrets or a random key
generated at startup (with a warning); in a container it comes from `Jwt__Key`.

## Where the money is decided

- `CartTotals.Calculate` is the only place that adds up a cart.
- Money rounds half away from zero, and the total is built from the rounded subtotal and the
  rounded shipping, so the numbers on the screen always add up.
- `OrderService.PlaceOrderAsync` runs inside a transaction: insert the order, insert the lines
  with price snapshots, decrement the stock, clear the cart. Either all of it happens or none.

## Adding a feature, in order

1. **Domain**: add the property or the entity, and any rule that belongs with it.
2. **Infrastructure**: add the `IEntityTypeConfiguration<T>` line, then a migration:
   ```bash
   dotnet ef migrations add AddSomething \
     --project src/Bookipedia.Infrastructure \
     --startup-project src/Bookipedia.Web
   ```
3. **Domain**: add the method to the interface (`ICatalogService`, `ICartService`, ...).
4. **Infrastructure**: implement it in the matching service.
5. **Web**: add the controller action and the view, or the API action and the DTO.
6. **Tests**: a unit test for the rule, an integration test for the endpoint or page.

## Questions you should be able to answer

**Why not one project?** Because a rule that lives in one place cannot drift. The split also
makes the tests fast and the intent obvious: reading `CartTotals` tells you it has no database.

**Why doesn't Domain reference EF Core?** So the rules stay testable and portable. EF Core
lives in Infrastructure, next to the configurations and the migrations.

**How do you stop the API and the website from disagreeing?** They call the same interfaces,
and those are implemented once, in Infrastructure.

**What happens when two people buy the last copy?** `OrderService` checks stock inside the
transaction before decrementing, so the second checkout fails with a clear message instead of
overselling. On SQLite, writes are serialised by the database itself. On SQL Server you would
add a `rowversion` column and let EF Core throw a concurrency exception; that is the next step,
and it is the honest answer if an interviewer asks.

**Where are the secrets?** Nowhere in the repository. The admin seed and the JWT key come from
user-secrets locally and from environment variables in a container. `appsettings.json` holds
only the shape, never a value.

**How do you know it works?** `dotnet test` runs 36 tests: the cart arithmetic, the cart
service, the order transaction, the pages and the API. CI runs the same command on every push.

## Running it

```bash
dotnet run --project src/Bookipedia.Web      # http://localhost:5072
dotnet test                                  # all tests
docker compose up --build                    # http://localhost:8080
```

- Website: <http://localhost:5072>
- API documentation: <http://localhost:5072/api/docs>
- OpenAPI document: <http://localhost:5072/openapi/v1.json>

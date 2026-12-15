# Bookipedia (.NET)

An online bookstore, rebuilt from a plain-PHP university project as a proper ASP.NET Core MVC application.
Browse a catalogue, search it, keep a wishlist, fill a cart, and place an order that is actually written to the database.

![Home page](docs/screenshot-home.jpg)

## What is in it

- **Catalogue** with 20 seeded books, categories, pagination and case-insensitive search
- **Book details** with description/details tabs, stock status and a quantity stepper
- **Accounts** with ASP.NET Core Identity: register, sign in, lockout, profile, logout as a POST
- **Wishlist** with a toggle that reflects the database
- **Cart** with server-side quantity rules, live totals and a shipping threshold
- **Checkout** that writes an order and its lines in one transaction, decrements stock and clears the cart
- **Order history** that keeps the price the buyer paid, even if the book's price changes later
- **Admin area** for books, categories and orders, with validated cover uploads

## Stack

| Layer | Choice |
|---|---|
| Runtime | .NET 10 (LTS) |
| Web | ASP.NET Core MVC + Razor views |
| Data | EF Core 10 with SQLite |
| Auth | ASP.NET Core Identity (roles, lockout, password hashing) |
| Front end | The original Figma CSS, Bootstrap 5.3.3 and bootstrap-icons 1.11.3, vendored into `wwwroot/lib` |
| API | A versioned REST API (`/api/v1`) with OpenAPI + Swagger UI, sharing the same services as the pages |
| Tests | xUnit: unit tests for the cart and order logic, integration tests over the real pipeline and the API |
| CI | GitHub Actions: restore, build and test on every push and pull request |

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (10.0.4xx). The project targets `net10.0`, so the .NET 8 SDK cannot build it.
- A Visual Studio that supports .NET 10 (Visual Studio 2026, 18.0 or newer) if you want to use the IDE. Visual Studio 2022 can only target .NET 9 and below; with it, run the project from a terminal instead.
- Nothing else. No database server and no Node.
- Docker is optional: it is only needed for the one-command container run.

## Run it

```bash
git clone https://github.com/YoussefElazrk/bookipedia-dotnet.git
cd bookipedia-dotnet

dotnet restore
dotnet run --project src/Bookipedia.Web
```

Open <http://localhost:5072>.

On first start the app creates `bookipedia.db`, applies the EF Core migrations and seeds 14 categories and 20 books.
Delete that file to start from an empty store again.

### Without installing the SDK

```bash
docker compose up --build
```

Open <http://localhost:8080>. The database lives in a named volume, so `docker compose down -v` is what
throws it away. Copy `.env` values (admin email and password, `JWT_KEY`) from your shell if you want them.

## REST API

The site is a normal MVC application; next to it, under `/api/v1`, is a JSON API that an app or a script can use.
Both call the same services, so the rules are identical.

- Swagger UI: <http://localhost:5072/api/docs>
- OpenAPI document: <http://localhost:5072/openapi/v1.json>

| Endpoint | What it does |
|---|---|
| `GET /api/v1/books?search=&category=&page=&pageSize=&sort=` | Paged, searchable, sortable catalogue |
| `GET /api/v1/books/{id}` | One book, or a 404 problem document |
| `GET /api/v1/books/best-sellers` | The best-seller shelf |
| `GET /api/v1/categories` | Categories with their book counts |
| `POST /api/v1/auth/token` | Email + password in, a bearer token out |
| `GET /api/v1/auth/me` | The current account |
| `GET/POST/PUT/DELETE /api/v1/cart...` | Read the cart, add a line, set a quantity, remove a line |
| `GET /api/v1/orders`, `GET /api/v1/orders/{id}`, `POST /api/v1/orders` | Order history, one order, place an order |
| `POST/PUT/DELETE /api/v1/admin/books`, `/api/v1/admin/categories` | The admin writes, `Admin` role only |

```bash
TOKEN=$(curl -s -X POST http://localhost:5072/api/v1/auth/token \
  -H 'Content-Type: application/json' \
  -d '{"email":"you@example.com","password":"your-password"}' | jq -r .accessToken)

curl -s http://localhost:5072/api/v1/cart -H "Authorization: Bearer $TOKEN"
```

## Admin area

The admin pages live under `/admin` and require the `Admin` role. No admin account is seeded by default, so set one
once with user-secrets (the password never enters the repository):

```bash
cd src/Bookipedia.Web
dotnet user-secrets init
dotnet user-secrets set "Seed:AdminEmail" "you@example.com"
dotnet user-secrets set "Seed:AdminPassword" "a-password-you-choose"
```

Start the app again: the account is created and given the `Admin` role on startup. Sign in with it and open
<http://localhost:5072/admin>. A normal account that tries to open `/admin` gets the access denied page.

## Tests

```bash
dotnet test
```

- `CartServiceTests` covers the totals, the shipping threshold, the stock clamp and per-user isolation.
- `OrderServiceTests` covers the order transaction: lines written, stock decremented, cart cleared, a second submit refused, and price snapshots surviving a later price change.
- `CartTotalsTests` covers the money rules with no database at all: rounding, the free-shipping edge, and an empty cart.
- `StorefrontTests` boots the real pipeline against a throwaway SQLite file and checks the pages: catalogue paging, search, 404s, and the redirects for anonymous visitors.
- `ApiTests` does the same for the API: the OpenAPI document, paging and clamping, category filtering, 404s, the token endpoint, a full cart-and-order run with a bearer token, and a 403 for a reader who tries an admin endpoint.

## How the code is organised

Three projects, and the dependencies only point one way: `Web -> Infrastructure -> Domain`.

```
Bookipedia.sln
src/Bookipedia.Domain/           entities, the money rules, the service contracts (no EF Core, no ASP.NET)
src/Bookipedia.Infrastructure/   EF Core, migrations, seed, Identity, the service implementations
src/Bookipedia.Web/              Program.cs, MVC controllers, Areas/Admin, Api/, views, CSS, JS
tests/Bookipedia.Tests/          unit tests and integration tests
docs/architecture.md             the long version: what each project owns and why
docs/porting-notes.md            what changed against the PHP original and why
```

Read [docs/architecture.md](docs/architecture.md) before your first change. It walks through two requests
end to end and lists the order to add a feature in.

## Project layout

```
Bookipedia.sln
src/Bookipedia.Web/
  Program.cs                     composition root: services, pipeline, startup migration
  Controllers/                   Home, Books, Cart, Wishlist, Account, Orders
  Areas/Admin/                   role-gated book, category and order management
  Models/Entities/               EF Core entities
  Models/ViewModels/             what each view needs, nothing more
  Data/                          DbContext, entity configurations, migrations, seed
  Services/                      CartService, OrderService and their contracts
  ViewComponents/                the cart badge in the header
  Views/                         Razor views and partials
  wwwroot/                       CSS, JS, images, vendored Bootstrap and fonts
tests/Bookipedia.Tests/
docs/porting-notes.md            what changed against the PHP original and why
```

## How the money works

- Prices are `decimal`, never `double`.
- Subtotal, shipping and total are calculated in one place: `CartTotals.Calculate`, in the domain project.
  Money rounds half away from zero, and the total is built from the rounded numbers so the figures on screen add up.
- Shipping is free from the threshold in `appsettings.json` (`Store:FreeShippingThreshold`), otherwise `Store:ShippingCost` applies.
- Order lines store a snapshot of the title and unit price, so editing a book never rewrites an order that has already been placed.

## Changes from the PHP version

The original project is at [YoussefElazrk/Bookipedia](https://github.com/YoussefElazrk/Bookipedia). The port keeps the
Figma design and the user-facing features, and fixes what was broken. The full list is in
[docs/porting-notes.md](docs/porting-notes.md); the short version:

- checkout now creates a real order instead of clearing the cart and showing a "thank you" modal
- the cart's minus button now decreases the quantity
- `?page=0` and `?page=999` are clamped instead of producing a broken SQL offset
- every state change is a POST with an antiforgery token; nothing is changed by following a link
- queries are parameterised through EF Core, and Razor encodes output by default
- login no longer reveals which email addresses are registered
- an unknown book returns a real 404
- genre, language, page count, publisher and publication date are columns, not one text blob
- one cover path per book instead of two crops

## Notes on choices

- **SQLite is the default database.** It means the project runs with one command on any machine. To use SQL Server instead, change `UseSqlite` to `UseSqlServer` in `src/Bookipedia.Infrastructure/DependencyInjection.cs`, set a SQL Server connection string, delete `src/Bookipedia.Infrastructure/Data/Migrations` and run
  `dotnet ef migrations add InitialCreate --project src/Bookipedia.Infrastructure --startup-project src/Bookipedia.Web`.
- **The catalogue is deliberately neutral.** The PHP seed contained a title no portfolio should ship, so it was replaced with a different book and a matching cover.
- **Shipping is not free on every order any more.** The original said "Free" and showed the subtotal as the total. The store now has a threshold, which is visible in the cart.
- **Not included on purpose:** card payments, email confirmation, password reset mail and deployment. They need services and credentials that do not belong in a demo repository.

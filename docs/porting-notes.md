# Porting notes: PHP to ASP.NET Core

What the original project did, what the .NET version does instead, and why.

## 1. Shape of the app

| PHP | .NET |
|---|---|
| One file per URL, `include` for shared markup | One request pipeline, controllers and Razor views |
| `connect.php` opened `mysqli` on every page | `BookipediaDbContext` from dependency injection, scoped per request |
| `session_start()` in seven files, `$_SESSION['user_id']` | ASP.NET Core Identity cookie, `User` principal |
| `header.php` ran `SUM(quantity)` on every page load | `CartBadgeViewComponent`, and only when there is a signed-in user |
| Query strings carried every action (`?remove=`, `?action=logout`) | Routes and POST actions |

## 2. The defects in the original, and what happens now

1. **The minus button added a copy.** `cart_logic.php` read `$_POST['quantity']`, which the update call never sent, so every update fell back to 1. Now `POST /cart/set-quantity` sets an absolute quantity, clamped to 1..min(stock, per-line cap). Covered by `CartServiceTests`.
2. **Checkout wrote no order.** `cart_logic.php` deleted the cart and redirected to a modal. Now `OrderService.PlaceOrderAsync` writes an `Order`, its `OrderItem` lines, decrements stock and clears the cart inside one transaction. Covered by `OrderServiceTests`.
3. **`?page` was never clamped.** `?page=0` produced `OFFSET -10`. Now the page is clamped to 1..totalPages and both ends are covered by integration tests.
4. **Pagination images only existed for pages 1 and 2.** Now the arrows are icon buttons and the page count is real.
5. **Stored XSS.** Titles, authors and descriptions were echoed raw. Razor encodes every `@expression`; no `Html.Raw` is used anywhere in the views.
6. **State changes over GET.** Remove, logout and checkout were links. All three are POST with `[ValidateAntiForgeryToken]`.
7. **No CSRF token anywhere.** Every form gets one from the form tag helper; the fetch calls send the token in the `RequestVerificationToken` header.
8. **Login leaked registered emails** ("User not found" vs "Invalid password"). One message now covers both, and lockout is on.
9. **`die("Book not found.")` with HTTP 200.** `BooksController.Details` returns `NotFound()`, and the app has a 404 page.
10. **`$` hardcoded in eight places.** `StoreSettings.FormatPrice` formats through a culture from configuration.
11. **Two cover paths per book.** One `CoverImagePath`; CSS handles the crop.
12. **`index.php` had no opening `<?php`.** Not an issue in Razor.

## 3. Data model changes

- `books.details` was one string, `'Psychology · English · 400 pages · Publication: 2012-02-28'`. It is now `CategoryId` (a real `Category` row), `Language`, `PageCount`, `PublishedOn` and `Publisher`.
- `original_price` plus `discount_percent` were two columns that could disagree. Now one `Price` plus a nullable `ListPrice`, and the discount is computed.
- `orders` held a total and nothing else, so it could not answer "what was in order 12". Now `Order` + `OrderItem` with a title and unit price snapshot per line, plus shipping details copied at checkout.
- `cart` and `wishlist` had composite primary keys and no user foreign key on `cart`. Both are entities with a unique index on (user, book) and foreign keys on both sides.
- Identity replaces the `users` table. The two seeded PHP users were not migrated: their bcrypt hashes are not Identity's format and they were throwaway test rows.

## 4. Not ported, on purpose

- String-built SQL (`mysqli_real_escape_string` is a habit, not a fix)
- Hardcoded `root` with an empty password in a committed file
- Hand-rolled session auth
- The fake checkout and the "thank you" modal
- Free-text `details` and duplicate price columns
- Bootstrap and fonts from a public CDN: both are vendored under `wwwroot/lib`, and the three Google font families are self-hosted as latin-subset woff2
- The joke blurb on the detail page ("9 out of 10 scientists agree..."); the real `ShortDescription` is shown instead

## 5. What was added

- Admin area: book CRUD with validated cover upload (extension, 2 MB limit and a magic-byte check), category CRUD, order list and status changes
- Checkout form with server-side validation and profile prefill
- Order history and order details
- Stock tracking, with the cart clamped to what is actually available
- xUnit test suite covering the money and the transaction
- A 404 page, an error page and structured logging through `ILogger`

## 6. Order the work was done in

1. Skeleton, layout, CSS and assets
2. Entities, `DbContext`, migrations, seed
3. Catalogue reads and pagination
4. Search
5. Identity and profile
6. Wishlist
7. Cart
8. Checkout and orders
9. Admin
10. Hardening: validation, 404, tests, README

## 7. After the port: from a straight copy to a portfolio project

The port above reproduced the PHP app in .NET. A second pass turned it into something that
stands on its own.

### Layers

- `Bookipedia.Domain`: entities, the cart arithmetic (`CartTotals.Calculate`), the service
  contracts. No EF Core, no ASP.NET, no logging.
- `Bookipedia.Infrastructure`: `DbContext`, entity configurations, migrations, seed, Identity,
  and the classes that implement the domain contracts.
- `Bookipedia.Web`: controllers, views, the admin area, the REST API, the composition root.
- The migration files moved to Infrastructure and kept their id, so an existing database is
  still "up to date" and nothing had to be recreated.

### REST API

- `/api/v1` covers books, categories, cart, orders, auth and the admin writes.
- The API and the pages share `ICatalogService`, `ICartService`, `IOrderService` and
  `IAdminCatalogService`, so a rule exists once. The duplicate-title check and the
  "cannot delete a book that sits on an order" rule moved out of the admin controller into
  `AdminCatalogService` for exactly this reason.
- OpenAPI document at `/openapi/v1.json`, Swagger UI at `/api/docs`.
- Bearer tokens for app clients (`POST /api/v1/auth/token`), cookies still work for the
  browser. API controllers accept either scheme.
- Errors are RFC 7807 problem documents with the `application/problem+json` media type, and
  an API request that is not signed in gets `401`, never a redirect to the sign-in page.

### User experience

- `wwwroot/css/responsive.css`: a phone breakpoint for every screen, plus a tablet one. The
  Figma stylesheet stays untouched.
- Category chips on the catalogue, and the pagination now keeps the active filter.
- Empty states finished on the catalogue (no results, empty category), cart, wishlist, orders.

### Delivery

- `.github/workflows/ci.yml` restores, builds and tests on push and pull request, then builds
  the container image.
- `Dockerfile` + `docker-compose.yml`: one command to run the app without the SDK, with the
  database in a volume and the app running as a non-root user.
- `docs/architecture.md`: the layers explained in plain English, with two request walk-throughs,
  the order to add a feature in, and the questions an interviewer will ask.

### Bugs fixed on the way

- The status-code-pages middleware re-executed API `401` responses as `POST`, which turned them
  into `405 Method Not Allowed`. It is now scoped to non-`/api` paths.
- `CartTotals` rounded the total from unrounded inputs, so a cart could show a subtotal and a
  total that did not add up. Money now rounds first, then adds.
- `Microsoft.Bcl.Cryptography` came in transitively at a version with a known advisory; it is
  pinned to the patched 10.0.16.

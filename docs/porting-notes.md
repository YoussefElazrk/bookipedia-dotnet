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

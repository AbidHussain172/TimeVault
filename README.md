# TimeVault – ASP.NET Core MVC E-Commerce (Watch Store)

A database-driven e-commerce web application for a watch store, built for the *ASP.NET Core MVC E-Commerce with Docker, Azure and DevOps* semester project.

**Stack:** ASP.NET Core MVC (.NET 10) · C# · SQL Server · Entity Framework Core (Code-First + Migrations) · ASP.NET Core Identity · Bootstrap 5 · Docker / Docker Compose · GitHub Actions · Azure App Service + Azure SQL.

## Features (assignment modules)

| # | Module | Where |
|---|--------|-------|
| 1 | Registration, login/logout, hashed passwords, validation, Admin/Customer roles, lockout after 5 failed logins | `AccountController`, Identity |
| 2 | Profile (name, phone), change password, delivery address book (add/edit/delete/default) | `ProfileController`, `AddressesController` |
| 3 | Products: add/edit/deactivate, image upload (JPG/PNG/WEBP ≤ 5 MB), price, stock, availability | `Areas/Admin/ProductsController` |
| 4 | Categories: create/update/delete (blocked while in use); products by category | `Areas/Admin/CategoriesController` |
| 5 | Browse, details page, search by name/SKU, filter by category/brand/in-stock, sort by price/name/newest, availability + ratings | `ProductsController` |
| 6 | Persistent shopping cart (per customer, in the database): add/remove/update, subtotal, total, stock validation | `CartController`, `CartService` |
| 7 | Orders: unique order number (`TV-yyyyMMdd-XXXXXXXX`), details, history, status tracking, admin status updates (Pending → Confirmed → Processing → Shipped → Delivered / Cancelled), customer can cancel early orders | `OrderService`, `MyOrdersController`, `Areas/Admin/OrdersController` |
| 8 | Checkout: saved or new address, order summary, final payable amount, **Cash on Delivery**, payment status (`Payment` table). No card data is collected | `CheckoutController` |
| 9 | Admin dashboard: customers, products, orders, total sales, pending orders, low stock | `Areas/Admin/DashboardController` |
| 10 | Inventory: stock reduced on order, overselling blocked (app check + DB check constraint), stock restored on cancellation | `OrderService` |
| 11 | Reviews & ratings (only after delivery, one per product), admin hide/show/delete | `ReviewService`, `Areas/Admin/ReviewsController` |
| 12 | Reports: customer order history, order details, sales report by date range, product-wise sales, order-status report | `ReportService`, `Areas/Admin/ReportsController` |

Also: admin **Customers** page (search, order stats, lock/unlock), friendly 404/403/500 pages, `/health` endpoint (app + database), security headers.

## Run locally (Visual Studio)

1. Install the **.NET 10 SDK** and SQL Server Express/Developer.
2. Open `TimeVault.sln`. Check the connection string in `TimeVault.Web/appsettings.json`.
3. Create the first administrator **without committing the password**, using user-secrets:
   ```bash
   cd TimeVault.Web
   dotnet user-secrets set "SeedAdmin:Email" "admin@timevault.local"
   dotnet user-secrets set "SeedAdmin:Password" "ChangeThis123"
   ```
   (Environment variables `SeedAdmin__Email` / `SeedAdmin__Password` also work.)
4. Create / update the database (migrations are included):
   ```bash
   dotnet tool install --global dotnet-ef
   dotnet ef database update --project TimeVault.Web
   ```
   or set `"Database": { "MigrateOnStartup": true }` while developing.
5. Run (Ctrl+F5). Demo categories, brands and 8 products are seeded on first run.

> Existing database from the earlier version? `dotnet ef database update` applies `AddEcommerceModules`, which also back-fills order numbers and payment records for your old orders.

## Run with Docker

```bash
cp .env.example .env        # then edit the passwords
docker compose up --build
```
App: http://localhost:8080 · Health: http://localhost:8080/health · SQL Server for SSMS: `localhost,14333`.
Compose starts SQL Server, waits for its health check, applies migrations (`Database__MigrateOnStartup=true`) and seeds the admin from `.env`.

## Tests

```bash
dotnet test TimeVault.sln
```
xUnit tests cover order-status rules, validation, cart, ordering/inventory, reviews and reports. See `docs/Testing-Report.md` for the full functional / validation / security / database / deployment test plan.

## CI/CD and Azure

* `.github/workflows/ci-cd.yml`: checkout → .NET SDK → restore → build → test → Docker build → push to GHCR → deploy to Azure (needs approval on the `production` environment) → smoke test `/health`.
* `.github/workflows/db-migrate.yml`: production migrations are **manual**: generates an idempotent SQL script, requires a backup confirmation and approval (`production-database` environment).
* Setup steps: `docs/Azure-Deployment.md`.

## Documentation

* `docs/ER-Diagram.md` – database design (Mermaid ER diagram)
* `docs/database-schema.sql` – full SQL schema generated from the migrations
* `docs/Testing-Report.md` – test plan and results
* `docs/Azure-Deployment.md` – Azure + GitHub setup

## Security notes

No secrets are committed (`SeedAdmin` credentials and connection strings come from user-secrets / environment variables / Azure app settings). Passwords are hashed by Identity, forms use anti-forgery tokens, all data access goes through EF Core (parameterised), admin areas require the Admin/SuperAdmin role, and customers can only see their own orders, carts and addresses.

> The demo watch names/photos are illustrative content only; replace them with your own verified inventory.

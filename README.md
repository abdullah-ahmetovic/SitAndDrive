# Sit & Drive

Sit & Drive ("Sjedi i vozi") is a car rental web application. A customer finds a car, books it for chosen dates and pays the invoice in KM or another currency; the administrator runs the car fleet and every reservation from request to refund.

## What the application does

**Customer**
- browses the car catalogue with filters (branch, make, model, year, price, free dates) and sorting, and opens a car's details and photo gallery;
- shares a car with a QR code on its page (scanned with a phone it opens the same page), copies the link or downloads the code as a PNG;
- registers, signs in and books a car after an availability check;
- follows the status of their reservations and cancels one until pickup;
- picks the payment currency of the invoice, downloads the invoice as a PDF and reviews the rental after it is closed.

**Administrator**
- adds, edits and deletes cars, uploads their photos (chosen or dragged onto the page, with a preview and a progress bar) and imports or exports the car list as CSV;
- approves or rejects reservations, marks an approved reservation the customer did not pick up (closed without an invoice), closes a rental with the real return day (the invoice is created), records payments and refunds;
- keeps the exchange rate list and the application settings (rental length, cancellation deadline, deposit);
- sees the dashboard: reservations by status, revenue by month, most rented cars and recent transactions;
- downloads a revenue report for a chosen period as a PDF: every payment and refund and the totals in KM;
- follows the background job that every night rejects pending reservations whose pickup day has passed, sees each of its runs and can start it at once.

Both roles can switch between light and dark mode. After 15 minutes without activity the user is signed out, with a warning and a countdown one minute before ("Nastavi rad" keeps the session). The step by step flow is in [`dokumenti/flow.md`](dokumenti/flow.md).

## Technologies

| Part | Technology |
|---|---|
| Backend | .NET 8, ASP.NET Core Web API, Clean Architecture (`Market.API`, `Market.Application`, `Market.Domain`, `Market.Infrastructure`, `Market.Shared`) |
| Application layer | CQRS with MediatR, FluentValidation in a pipeline behavior, one global exception handler |
| Concurrency | A `Version` column on cars, customers, reservations and invoices: of two requests that change the same row at once only the first is saved, the other gets 409 |
| Time | Days (pickup, return, "today") are counted in BiH time (`Europe/Sarajevo`), moments are saved in UTC |
| Database | SQL Server (LocalDB for development), EF Core with migrations, soft delete through a global filter |
| Security | JWT access token and refresh token, roles Admin and Customer, a rate limit on sign-in and registration (10 requests a minute per IP address) |
| Frontend | Angular 21 with NgModules (`AppModule`, `SharedModule` and a feature module per area, loaded on demand), Reactive Forms, Angular Material, Chart.js for the dashboard charts |
| Tests | xUnit unit and integration tests in `Market.Tests` |

## Run the application

Requirements: .NET 8 SDK, Node.js 22 or newer, SQL Server LocalDB (comes with Visual Studio).

**1. Backend**

```bash
cd Market.Backend/Market.API
dotnet run --launch-profile http
```

The API listens on `http://localhost:5177` (Swagger: `http://localhost:5177/swagger`). On start it applies all migrations to the LocalDB database `SitAndDrive` and, in the Development environment, adds the test data.

**2. Frontend**

```bash
cd SitAndDrive.Frontend/sitanddrive-web
npm ci
npx ng serve --configuration testing
```

Open `http://localhost:4200`. The `testing` configuration calls the API at `http://localhost:5177`. Plain `npx ng serve` expects the API on `https://localhost:7260` (`dotnet run --launch-profile https`).

**Test users** (created by the development seed)

| Role | Email | Password |
|---|---|---|
| Administrator | `admin@sitdrive.ba` | `Admin123!` |
| Customer | `customer@sitdrive.ba` | `Customer123!` |

A new customer can also register on the Registracija page.

**Demo data.** On the first start in Development the API also adds demo rentals of the test customer, counted from that day, so every screen can be tried at once: finished rentals with invoices paid in KM and EUR (one partial refund, one review), an approved rental the administrator can close today, a reservation the customer did not pick up, and a pending, a cancelled and a rejected reservation. A database that already has reservations gets nothing. For a clean start, delete the LocalDB database `SitAndDrive` and start the API again.

## Configuration and secrets

| File | Purpose |
|---|---|
| `appsettings.json` | Settings shared by every environment. It holds no secret: `Jwt:Key` is empty. |
| `appsettings.Development.json` | LocalDB connection and a public key marked `DEV_ONLY`, for local work only. |
| `appsettings.Testing.json`, `appsettings.IntegrationTests.json` | Keys marked `TESTING_ONLY` for the automated tests. |

In any other environment the API does not start without a real key, and it refuses the `DEV_ONLY` key. Set the values through environment variables:

```bash
Jwt__Key=<at least 32 random characters>
ConnectionStrings__Main=<SQL Server connection string>
```

Other settings: `Cors:AllowedOrigins` (frontend addresses), `Localization:Culture` (number and date format of texts the API builds, `bs-Latn-BA`), `FileStorage:RootPath` (folder for car photos, `Uploads`, not in git), `ExchangeRates:Provider` (`None`: the administrator enters rates; `Frankfurter`: rates can also be downloaded through `POST /Currencies/rates/refresh`), `RateLimiting:AuthPermitLimit` and `RateLimiting:AuthWindowSeconds` (sign-in and registration attempts per IP address, 10 in 60 seconds).

## Tests

```bash
cd Market.Backend
dotnet test

cd SitAndDrive.Frontend/sitanddrive-web
npx ng test --watch=false
```

## Documents

- [`dokumenti/flow.md`](dokumenti/flow.md): the rental flow from search to refund
- [`dokumenti/er-dijagram.png`](dokumenti/er-dijagram.png): ER diagram of the database
- [`dokumenti/slicne-aplikacije/`](dokumenti/slicne-aplikacije/): similar applications and what was taken from them
- [`db-backups/`](db-backups/): database backup and how to restore it
- [`SitAndDrive.Frontend/sitanddrive-web/README.md`](SitAndDrive.Frontend/sitanddrive-web/README.md): frontend structure and environments

Work is tracked as issues and pull requests on the GitHub Project board "Sit & Drive".

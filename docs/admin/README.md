# Open Business Directory - Admin portal

Back-office web application for administrators: a dashboard with the performance of the whole app, plus management of
users and businesses. Built with **.NET 10 Blazor WebAssembly** and **MudBlazor**.

```
admin-and-api/
  OpenDirectory.Application.Contracts.Admin     DTOs, filters and command contracts shared by host and client
  OpenDirectory.Presentation.Admin.Client       Blazor WebAssembly app (UI, auth, pages)
  OpenDirectory.Presentation.Admin.Host         ASP.NET Core host: serves the WASM app and its same-origin gateway
tests/
  OpenDirectory.Admin.Tests                     gateway HTTP integration tests (Host/) and client unit tests (Client/)
```

## How it fits with the API

The portal **does not call the public REST API**. It reuses the same libraries:

```
Domain -> Application (services, validators) -> Persistence (EF Core, repositories) + Infrastructure (JWT, BCrypt)
                                   \-> Web.Shared (JWT setup, current user, middleware)
Api   (mobile clients)      Admin.Host (this portal)       <- two hosts, one domain
```

A browser cannot open a database connection, so code running in WebAssembly cannot use `Application`/`Persistence`
directly. `Admin.Host` therefore runs them on the server and exposes a small same-origin gateway under `/bff/v1`
(`Endpoints/GatewayExtensions.cs`) that only forwards to the Application services. Authorisation, validation, optimistic
concurrency and error codes are all enforced in those services, so the gateway contains no business logic.
DTOs are shared with the client through a project reference to `Application.Contracts.Admin`.

## Features

* **Sign in** with e-mail and password. Only accounts with the `Admin` role can sign in (a regular user gets
  `ADMIN_REQUIRED`). JWT access token (15 min) plus rotating refresh token (30 days). The client refreshes silently
  before expiry and once after a `401`, in a single flight (rotation makes concurrent refreshes look like token reuse).
  Sign-out revokes the refresh token server-side.
* **Dashboard** (landing page): KPI cards with trend versus the previous period, traffic and growth charts, businesses by
  status, traffic by platform, top categories / countries / screens, rating distribution, top rated and most liked
  businesses, latest businesses and users, pending-review alert. Period: 7 / 30 / 90 days.
* **Users**: search and filter, create, edit (name, role, active), disable / enable (revokes sessions), reset password.
  An admin cannot disable or demote themselves.
* **Businesses**: search and filter by status / category / country, create, full edit, approve / reject / disable,
  delete, owner and latest reviews. `/businesses?status=Pending` deep-links the review queue.
* **Activity log**: page access records written by the mobile apps, filterable by text, platform and date.
* Light / dark theme (remembered), responsive layout, optimistic-concurrency conflict messages, localisable-ready
  error codes.

## Run

Requirements: .NET 10 SDK and the MySQL database of the main project (see the root [README](../../README.md)); the API (or
its seeder) must have created the admin account once (`admin@example.com` / `Admin1234!` in Development).

```bash
cd admin-and-api/OpenDirectory.Presentation.Admin.Host
# Development settings (appsettings.Development.json) use the same connection string and JWT secret as the API.
# Override for other setups; the JWT settings MUST match the API if tokens should be interchangeable:
export ConnectionStrings__Default="Server=127.0.0.1;Port=3306;Database=open_business_directory;User=...;Password=...;CharSet=utf8mb4"
export Jwt__Secret="<at least 32 random characters>"
ASPNETCORE_ENVIRONMENT=Development dotnet run --urls http://localhost:5200
```

Open <http://localhost:5200>. Health checks: `/health`, `/health/ready`.

Production: `dotnet publish admin-and-api/OpenDirectory.Presentation.Admin.Host -c Release` produces a single deployable that
contains the WebAssembly files. Put it behind HTTPS (the access token is stored in the browser's `localStorage`, so also
serve a restrictive Content-Security-Policy from your reverse proxy). Rate limiting for the auth endpoints is configured
with `RateLimiting:AuthPermitLimit` (per IP per minute).

## Tests

```bash
dotnet test tests/OpenDirectory.Admin.Tests   # 15 gateway integration tests + 25 client unit tests
```

The Application-level behaviour behind the portal (admin-only login, user management, dashboard aggregation) is covered by
`tests/OpenDirectory.Application.Tests/AdminPortalTests.cs`.

# Open Business Directory - Development Plan

Source of requirements: [Initial Instruction.md](Initial%20Instruction.md).
Scope of this plan: **Database, REST API, Mobile app**. The Admin Web Portal was added afterwards as a Blazor WebAssembly host/client pair (see [docs/admin/README.md](docs/admin/README.md)); it reuses the `Application`/`Infrastructure`/`Persistence` projects and the shared `Web.Shared` project instead of calling the API. The solution was later restructured into a single `OpenBusinessDirectory.slnx` (see [ADR 0001](docs/adr/0001-solution-structure.md)); the layout below is the original plan.

Working rules for myself:
- Work phase by phase, in order. Tick a box (`[x]`) only after the item builds/tests green.
- After each phase: build, run tests, commit-ready state (no broken builds left behind).
- Keep code simple and consistent; no speculative features beyond this plan.
- Never hard-code secrets; use configuration / environment variables.

## 0. Environment facts (verified)
- .NET SDK 10.0.x, Node 22 / npm 9, MySQL 8.4 server installed but system MySQL is not accessible (AppArmor/no credentials) -> a private MySQL 8.4 from the generic tarball runs on port 3307 (`~/mysql-local`, data in `~/obd-mysql`, outside the repo). Dev user `obd` / `obd_dev_pw`.
- NuGet and npm registries reachable.
- Pomelo (MySQL EF provider) has no EF Core 10 release yet -> API targets `net10.0` with EF Core 9.0 + Pomelo 9.0.0 (fully supported on .NET 10).
- Deviations from the design: errors use RFC 7807 problem details (no success envelope: success bodies are the DTO / `PagedResult<T>` directly); admin user and demo data are seeded by the API (`Seed` config section) instead of SQL; `rating_avg` is mapped as `double`.

## 1. Repository layout
```
/api                      .NET 10 solution
  OpenBusinessDirectory.sln
  src/
    OpenBusinessDirectory.Domain          entities, enums, domain exceptions (no dependencies)
    OpenBusinessDirectory.Application     DTOs, service interfaces, services, validators, abstractions
    OpenBusinessDirectory.Infrastructure  EF Core (Pomelo MySQL), repositories, UoW, JWT, social token validators, logging sinks
    OpenBusinessDirectory.Api             controllers, filters, middleware, DI composition root, Swagger
  tests/
    OpenBusinessDirectory.Application.Tests   unit tests (xUnit, Moq-free fakes / SQLite in-memory)
    OpenBusinessDirectory.Api.Tests           integration tests (WebApplicationFactory + SQLite)
/database
  001_schema.sql          tables, indexes, FKs (guid PKs as CHAR(36))
  002_audit_triggers.sql  generated: audit triggers (INSERT/UPDATE/DELETE) for every table
  003_seed.sql            categories, countries, demo admin/user, sample businesses
  tools/gen_triggers.py   generator for 002
/mobile                   Expo (React Native + TypeScript) app
PLAN.md
```

## 2. Domain model
Every table: `id CHAR(36)` GUID PK, `created_at`, `updated_at`, `row_version INT` (optimistic concurrency token), soft state where noted.

| Table | Purpose / key columns |
|---|---|
| `users` | email (unique), password_hash (nullable for social), display_name, avatar_url, role (User/Admin), preferred_language (en/my), is_active, last_login_at |
| `user_external_logins` | user_id, provider (Facebook/Google), provider_key; unique(provider, provider_key) |
| `refresh_tokens` | user_id, token_hash, expires_at, revoked_at, device info |
| `categories` | name_en, name_my, icon, sort_order, is_active |
| `businesses` | owner_user_id, category_id, name, description, phone, email, website, address, city, state, country_code, latitude, longitude, image_url, status (Pending/Approved/Rejected/Disabled), like_count, favorite_count, rating_avg, rating_count |
| `business_likes` | business_id, user_id; unique pair |
| `business_favorites` | business_id, user_id; unique pair |
| `business_ratings` | business_id, user_id, rating 1-5, comment (optional); unique pair |
| `page_activity_logs` | user_id (nullable), page_name, http_method, path, query_string, device_id, platform, app_language, ip_address, user_agent, accessed_at |
| `audit_logs` | table_name, record_id, action (I/U/D), old_values JSON, new_values JSON, changed_by (DB user), changed_at |

DB requirements:
- Guid PKs everywhere; audit trigger set (AFTER INSERT/UPDATE/DELETE) for **every** table except `audit_logs` itself.
- Triggers produce JSON snapshots with `JSON_OBJECT`.
- Denormalised counters on `businesses` are updated by the API in the same transaction as the like/favorite/rating change.

## 3. API design (.NET 10, REST, versioned `/api/v1`)
Architecture & standards
- Clean/onion layering as laid out above; dependencies point inward.
- Patterns: Repository + Unit of Work, Service layer, Options pattern, Strategy (social token validators per provider), Factory (token service), Specification-lite query objects for filtering, Result/ApiResponse envelope.
- DI everywhere (constructor injection, interfaces in Application), `AddXxx` extension methods per layer.
- Logging: Serilog (console + rolling file), levels Trace..Critical, request logging, correlation id (`X-Correlation-Id`) enriched into every log, no sensitive data logged.
- Global exception-handling middleware -> RFC 7807 `ProblemDetails` with stable `code` field (mobile maps `code` to localized text).
- Validation: FluentValidation for request DTOs.
- Auth: JWT access token (short) + rotating refresh token; BCrypt password hashing; role-based authorization (`User`, `Admin`).
- Optimistic concurrency: `row_version` is an EF concurrency token incremented on every update (`SaveChanges` override); update DTOs carry `rowVersion`; conflict -> HTTP 409 `CONCURRENCY_CONFLICT`. Also `ETag`/`If-Match` not required.
- Pagination: `page`, `pageSize` query -> `PagedResult<T>` `{ items, page, pageSize, totalCount, hasMore }`.
- Page activity log: `[PageActivity("PageName")]` action filter writes to `page_activity_logs` on every data load (mobile sends `X-Screen-Name`, `X-Device-Id`, `X-Platform`, `Accept-Language`); failures in logging never break the request.
- Swagger/OpenAPI with JWT security scheme, health check `/health`, CORS config, rate limiting on auth endpoints, security headers.

Endpoints
- Auth: `POST /auth/register`, `POST /auth/login`, `POST /auth/social` (provider + token), `POST /auth/refresh`, `POST /auth/logout`
- Users: `GET /users/me`, `PUT /users/me` (profile, language, rowVersion)
- Lookups: `GET /categories`, `GET /countries`
- Businesses: `GET /businesses` (search, category, country, city, minRating, sort, paging), `GET /businesses/{id}`, `POST /businesses` (auth, starts Pending), `PUT /businesses/{id}` (owner/admin, rowVersion), `DELETE /businesses/{id}` (owner/admin), `GET /businesses/mine`
- Engagement: `PUT|DELETE /businesses/{id}/like`, `PUT|DELETE /businesses/{id}/favorite`, `GET /businesses/favorites`, `PUT /businesses/{id}/rating` (rating + optional comment), `DELETE /businesses/{id}/rating`, `GET /businesses/{id}/ratings` (paged)
- Admin (support for later portal): `GET /admin/users`, `PATCH /admin/users/{id}` (enable/disable/role, rowVersion), `GET /admin/businesses`, `PATCH /admin/businesses/{id}/status`
- Public listings only return `Approved` businesses; owners see their own in any status.

Tests: service unit tests (auth, business, engagement, concurrency), API integration tests (register/login/CRUD/like/favorite/rate/paging/409/401/403/page activity logging).

## 4. Mobile app (Expo, React Native, TypeScript)
Stack: Expo SDK (latest), `expo-router`, TanStack Query (infinite queries), Zustand (auth/theme/language), `i18next` + `react-i18next` + `expo-localization`, `expo-secure-store`, `expo-auth-session` (+ `expo-web-browser`) for Google & Facebook, `@expo/vector-icons`, `react-native-safe-area-context`, `react-native-reanimated` / `react-native-gesture-handler` as needed, Jest + `jest-expo` + React Native Testing Library.

Requirements mapping
- Professional look, easy to use: design tokens (colors, spacing, typography), reusable component kit (Button, Input, Card, Badge, Avatar, RatingStars, EmptyState, ErrorState, Skeleton, Screen).
- Dark mode: light/dark/system theme (persisted), `useTheme()` everywhere; no hard-coded colors in screens.
- Localization: English + Myanmar (`en.json`, `my.json`); every label, placeholder, button, error, empty state uses `t()`; language switcher in Settings; Myanmar-capable font fallback; API `code` -> localized error.
- Listings: every list uses `FlatList` with pull-to-refresh and lazy loading (infinite scroll via `onEndReached`), shared `PagedList` component.
- Dropdowns: all selects use a shared `SelectSheet` bottom sheet (slide-up modal) - no centered popups/dialogs for selection (category, country, sort, language, theme, rating filter).
- Registration/login: manual (email+password), Google, Facebook.
- Page activity: API client attaches `X-Screen-Name`, `X-Device-Id`, `X-Platform`, `Accept-Language` headers on page data loads so the API logs page access.

Screens
- Auth: Welcome/Login, Register, (guest browsing allowed)
- Tabs: Home (search + category chips + featured/recent), Explore (filters, sort, list), Favorites (auth), Profile/Settings (auth state, language, theme, my businesses, logout)
- Business Detail (info, call/website/map actions, like, favorite, rate + comment, ratings list)
- Submit/Edit Business form (category, country selects via bottom sheet), My Businesses
- Settings (language, theme, about/version) live on the Profile tab; Edit profile screen

Quality: strict TS (`tsc --noEmit` clean), ESLint clean, unit tests for stores/utilities/components, API client centralised with token refresh + 409 handling.

## 5. Execution checklist

### Phase A - Setup
- [x] A1 Update `.gitignore` (node_modules, .expo, logs, env files)
- [x] A2 Start private MySQL instance (port 3307) and create `obd` user for dev
### Phase B - Database
- [x] B1 `001_schema.sql`
- [x] B2 `gen_triggers.py` -> `002_audit_triggers.sql`
- [x] B3 `003_seed.sql` (categories + countries)
- [x] B4 Apply scripts to dev DB; verify triggers write `audit_logs`
### Phase C - API
- [x] C1 Solution + 4 projects + 2 test projects, package references
- [x] C2 Domain entities/enums/exceptions
- [x] C3 Application: DTOs, interfaces, validators, services
- [x] C4 Infrastructure: DbContext (Pomelo), configurations, concurrency, repositories/UoW, JWT, password hasher, Google/Facebook validators
- [x] C5 Api: Program.cs, DI, Serilog, middleware (correlation, exceptions), filters (page activity), controllers, Swagger, health, rate limiting
- [x] C6 Unit + integration tests green (29 + 9)
- [x] C7 Run API against MySQL dev DB and smoke test with curl
### Phase D - Mobile
- [x] D1 Expo TS project, dependencies, folder structure (`src/app` routes, `src/{api,components,i18n,store,theme,hooks,utils}`)
- [x] D2 Theme (light/dark), component kit, `SelectSheet`, `PagedList`
- [x] D3 i18n (en/my) with all strings
- [x] D4 API client (auth header, refresh, headers for page activity, error mapping) + stores
- [x] D5 Auth screens (manual, Google, Facebook)
- [x] D6 Home, Explore, Detail, Favorites, Profile/Settings
- [x] D7 Submit/Edit/My businesses, engagement (like/favorite/rate)
- [x] D8 Lint, type-check, tests green; `expo export` build check
### Phase E - Finish
- [x] E1 README with setup/run instructions for DB, API, mobile
- [x] E2 Final full build + test run of API and mobile; fix remaining issues

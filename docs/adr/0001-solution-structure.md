# ADR 0001: Solution structure

Status: accepted

## Context

The API and the admin portal lived in two separate solutions (`api/`, `admin/`), the admin portal reached into
`api/src/...` projects (the old layout), and DTOs/persistence were mixed into the Application and Infrastructure projects. The Blazor
WebAssembly client referenced the whole Application layer (FluentValidation, services) just to get DTOs.

## Decision

One solution (`admin-and-api/OpenDirectory.slnx`) with the layout below. Dependencies point inwards.

```
docs/                                          ADRs and design documents
database/                                      SQL schema, audit triggers, seed scripts
admin-and-api/
  OpenDirectory.slnx                           solution (also lists the test projects and docs)
  OpenDirectory.Domain                         entities, enums, exceptions
  OpenDirectory.Application                    services (use cases), abstractions, validators, options
  OpenDirectory.Application.Contracts.Api      mobile/public request & response models, PagedResult
  OpenDirectory.Application.Contracts.Admin    admin portal DTOs, filters, command contracts
  OpenDirectory.Infrastructure.Persistence     EF Core DbContext, configurations, repositories, seeder
  OpenDirectory.Infrastructure                 clock, password hashing, JWT, social token validation
  OpenDirectory.Presentation.Api               ASP.NET Core Web API for mobile clients
  OpenDirectory.Presentation.Admin.Host        admin BFF (auth session, gateway endpoints, serves the SPA)
  OpenDirectory.Presentation.Admin.Client      Blazor WebAssembly admin SPA
  OpenDirectory.Presentation.Web.Shared        middleware / auth / health plumbing shared by both hosts
tests/
  OpenDirectory.Domain.Tests
  OpenDirectory.Application.Tests
  OpenDirectory.Api.IntegrationTests
  OpenDirectory.Admin.Tests                    host (gateway) and client tests
```

Folder names equal project names and root namespaces. The logical layers (Domain, Application, Infrastructure,
Presentation) are solution folders in the `.slnx` and the second segment of each name.

Project references (names without the `OpenDirectory.` prefix):

| Project | References |
| --- | --- |
| Domain | none |
| Application.Contracts.Api | Domain (shared enums) |
| Application.Contracts.Admin | Application.Contracts.Api |
| Application | Domain, Application.Contracts.Api, Application.Contracts.Admin |
| Infrastructure.Persistence | Application |
| Infrastructure | Application |
| Presentation.Web.Shared | Application, Infrastructure, Infrastructure.Persistence |
| Presentation.Api | Application, Application.Contracts.Api, Infrastructure, Infrastructure.Persistence, Presentation.Web.Shared |
| Presentation.Admin.Host | Application, Application.Contracts.Admin, Infrastructure, Infrastructure.Persistence, Presentation.Web.Shared, Presentation.Admin.Client |
| Presentation.Admin.Client | Application.Contracts.Admin |

## Notes

- `Presentation.Web.Shared` is an addition to the original layout: both hosts share the same middleware, JWT setup and health
  checks, so it sits in Presentation.
- Composition roots call `AddApplication()`, `AddInfrastructure(config)` and `AddPersistence(config)`.
  Tests use `AddPersistenceCore(config)` to get repositories without the MySQL provider.
- Contracts reference Domain only for the `UserRole` / `BusinessStatus` enums, which are part of the wire format.
- The mobile apps (`mobile/`, `mobile-react/`) are not .NET projects and are kept at the repository root.

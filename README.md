# Travel Management API

Backend API for the **Travel Management Platform**, a multi-tenant SaaS that helps travel agencies manage customers, travel packages, bookings, travel documents and payments.

Built with **ASP.NET Core (.NET 10)**, **Clean Architecture**, **Entity Framework Core** and **PostgreSQL (Neon)**.

> **Status:** Phase 2 – Development environment setup.

## Platform repositories

| Repository | Description |
|---|---|
| **travel-management-api** (this repo) | ASP.NET Core Web API: business logic, auth, data access |
| [travel-management-web](https://github.com/Adheeshadeshan/travel-management-web) | Next.js staff/admin portal |
| [travel-management-mobile](https://github.com/Adheeshadeshan/travel-management-mobile) | React Native (Expo) customer app |

## Documentation

| Document | What it covers |
|---|---|
| [Architecture overview](docs/architecture.md) | Components, communication, auth, multi-tenancy, hosting, testing |
| [Database schema](docs/database.md) | Entities, relationships, conventions, indexes, sensitive data |
| [API conventions](docs/api-conventions.md) | URLs, versioning, errors, paging, auth, OpenAPI |
| [Architecture Decision Records](docs/adr/README.md) | Why each major technical decision was made |

## Tech stack

- **Runtime:** .NET 10 (LTS), ASP.NET Core Minimal APIs
- **Architecture:** Clean Architecture modular monolith (Domain, Application, Infrastructure, Api)
- **Data:** EF Core + Npgsql, PostgreSQL on Neon
- **Auth:** JWT access tokens + rotating refresh tokens, permission-based authorization
- **Quality:** FluentValidation, Serilog, ProblemDetails, OpenAPI + Scalar
- **Testing:** xUnit, Shouldly, NSubstitute, Testcontainers

## Getting started

### Prerequisites

| Tool | Version |
|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download/dotnet/10.0) | 10.0 (pinned in [`global.json`](global.json)) |
| Git | any recent version |
| [Node.js](https://nodejs.org/) | 26 (LTS) — for the web and mobile repos |
| [pnpm](https://pnpm.io/) | 12.29 — for the web and mobile repos |
| [GitHub CLI](https://cli.github.com/) | any recent version (optional) |
| [Android Studio](https://developer.android.com/studio) | 2026.2 or later — Android emulator for the mobile app |

Docker is needed later for integration tests against a real PostgreSQL container (Phase 3).

### Build, run and test

```bash
git clone https://github.com/Adheeshadeshan/travel-management-api.git
cd travel-management-api

dotnet build                                   # zero warnings allowed (warnings are errors)
dotnet test                                    # all test projects
dotnet run --project src/TravelManagement.Api  # http://localhost:5080
```

Code coverage: `dotnet test -- --coverage --coverage-output-format cobertura`.

### Database (Neon)

The database is a Neon PostgreSQL project (`travel-management`, region `aws-ap-southeast-1`, Free plan) with two branches:

| Neon branch | Used for |
|---|---|
| `main` | Production |
| `dev` | Local development |

Each branch has two roles:

| Role | Used by | Privileges |
|---|---|---|
| `neondb_owner` | EF Core migrations only | Owns the schema |
| `travel_app` | The running API | Read/write rows only (`SELECT`, `INSERT`, `UPDATE`, `DELETE`); cannot change the schema |

The API uses the **pooled** endpoint (host contains `-pooler`). Migrations use the **direct** endpoint, because schema changes need a session-level connection that a connection pooler can't provide.

#### Configuration keys

| Key | Value |
|---|---|
| `ConnectionStrings:Default` | Pooled connection string for the `travel_app` role |
| `ConnectionStrings:Migrations` | Direct connection string for the `neondb_owner` role |

Format (Npgsql):

```text
Host=<endpoint>-pooler.<region>.aws.neon.tech;Database=neondb;Username=travel_app;Password=<password>;SSL Mode=Require;Channel Binding=Require
```

> **Never commit connection strings or passwords.** Locally they live in .NET user secrets (outside the repo). In CI and hosting they are environment secrets. As environment variables, the keys become `ConnectionStrings__Default` and `ConnectionStrings__Migrations`.

#### Set the local secrets

Get the values from the Neon console (**Connect** → branch `dev` → choose the role → toggle **Connection pooling**). Then run:

```bash
dotnet user-secrets set "ConnectionStrings:Default" "<pooled travel_app connection string>" --project src/TravelManagement.Api
dotnet user-secrets set "ConnectionStrings:Migrations" "<direct neondb_owner connection string>" --project src/TravelManagement.Api
dotnet user-secrets list --project src/TravelManagement.Api   # check (prints values, so don't share the output)
```

User secrets are stored in `%APPDATA%\Microsoft\UserSecrets\travel-management-api\secrets.json` (Windows) or `~/.microsoft/usersecrets/travel-management-api/secrets.json` (macOS/Linux).

#### The `travel_app` role

The `travel_app` role was created with SQL instead of the Neon console. Roles created through the Neon console or API get `neon_superuser` membership, which is far more than the app needs. To reset its password (for example on `main` before deploying), run this in the Neon SQL editor on that branch:

```sql
ALTER ROLE travel_app PASSWORD '<new strong password>';
```

On `main`, `travel_app` has no password yet, so it can't sign in. A password is set when the API is first deployed.

### Solution structure

```
TravelManagement.slnx
├── src/
│   ├── TravelManagement.Domain/           Entities and business rules (no dependencies)
│   ├── TravelManagement.Application/      Use cases, DTOs, validation, interfaces
│   ├── TravelManagement.Infrastructure/   EF Core, identity, storage, external services
│   └── TravelManagement.Api/              Minimal API endpoints and composition root
└── tests/
    ├── TravelManagement.Domain.UnitTests/
    ├── TravelManagement.Application.UnitTests/
    └── TravelManagement.Api.IntegrationTests/
```

Build settings shared by all projects live in [`Directory.Build.props`](Directory.Build.props); every NuGet version is declared once in [`Directory.Packages.props`](Directory.Packages.props) (central package management). Tests use xUnit v3 on Microsoft.Testing.Platform, with Shouldly and NSubstitute.

Architecture tests enforce the dependency rule: Domain references only .NET base libraries, and Application never references Infrastructure, ASP.NET Core or EF Core.

## Project management

Work is planned and tracked in Linear. Every branch and pull request references a Linear issue, for example `feature/cha-12-scaffold-api`.

## License

[MIT](LICENSE)

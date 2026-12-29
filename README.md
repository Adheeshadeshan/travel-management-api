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
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | any recent version — see [Running integration tests](#running-integration-tests) |
| [Node.js](https://nodejs.org/) | 26 (LTS) — for the web and mobile repos |
| [pnpm](https://pnpm.io/) | 12.29 — for the web and mobile repos |
| [GitHub CLI](https://cli.github.com/) | any recent version (optional) |
| [Android Studio](https://developer.android.com/studio) | 2026.2 or later — Android emulator for the mobile app |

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

#### Migrations

The database schema is defined in code with EF Core. Entity configurations live in `Infrastructure/Persistence/Configurations` and migrations in `Infrastructure/Persistence/Migrations`.

Migrations never run when the app starts; apply them yourself with the commands below. `dotnet ef` uses `ConnectionStrings:Migrations` (direct endpoint, `neondb_owner`), and the running API uses only `ConnectionStrings:Default`.

Install the pinned `dotnet-ef` version once after cloning:

```bash
dotnet tool restore
```

**Add a migration** after changing an entity or its configuration:

```bash
dotnet ef migrations add <Name> --project src/TravelManagement.Infrastructure --output-dir Persistence/Migrations
```

Read the generated file before applying it. If something is wrong, run `dotnet ef migrations remove --project src/TravelManagement.Infrastructure`, fix the entity or configuration, and add the migration again. Never edit or remove a migration that has already been applied to a shared database; add a new one instead.

**Apply migrations** to Neon `dev` (first check that your `Migrations` secret points to the `dev` branch):

```bash
dotnet ef database update --project src/TravelManagement.Infrastructure
```

On an empty database, the first run may log `Failed executing DbCommand` for `__EFMigrationsHistory`. This is harmless if the command ends with `Done.`

New tables need no `GRANT` statements. Default privileges give `travel_app` read and write access to every table that `neondb_owner` creates, so always run migrations as `neondb_owner`.

### Running integration tests

The integration tests run against a real PostgreSQL 18 database in a throwaway container, started by [Testcontainers](https://dotnet.testcontainers.org/). They never touch Neon and need no connection strings, but they do need a container runtime on your machine. The unit tests run without one.

#### Install Docker Desktop

1. Install [Docker Desktop](https://docs.docker.com/desktop/). On Windows, use the WSL 2 backend.
2. Start it and wait until it reports that the engine is running. It must be running whenever you run `dotnet test` for the whole solution or for the integration tests.

Testcontainers finds Docker Desktop by itself, so no environment variables are needed.

> **Check the licence on a company laptop.** Docker Desktop is free for personal use, education and small businesses (under 250 employees and under $10M revenue). Larger companies need a paid plan. Podman Desktop and Docker Engine inside WSL 2 are free alternatives, but this project isn't tested with them. Both may need `DOCKER_HOST` set, and Podman may also need `TESTCONTAINERS_RYUK_DISABLED=true`.

#### Check that it works

```bash
docker run --rm hello-world   # prints "Hello from Docker!"

docker run -d --rm --name pg-check -e POSTGRES_PASSWORD=test -p 5433:5432 postgres:18
docker exec pg-check psql -h localhost -U postgres -c "select version();"   # prints PostgreSQL 18.x
docker stop pg-check          # also removes the container
```

If `psql` can't connect, PostgreSQL is still starting: wait a few seconds and run that line again. Port 5433 avoids a clash with a PostgreSQL server already installed on 5432.

#### Run the tests

```bash
dotnet test --project tests/TravelManagement.Api.IntegrationTests
```

The first run also downloads the PostgreSQL image. If the tests fail with a message that Docker isn't running or is misconfigured, start Docker Desktop and try again.

CI needs no setup, because GitHub's Ubuntu runners include Docker.

#### How the tests use the database

- `ApiFactory` starts one container per test run, applies the migrations, and points the API at it. All test classes share it, and the container is removed at the end.
- Tests that use the database inherit from `DatabaseTest`. Before each test, [Respawn](https://github.com/jbogard/Respawn) deletes all rows, so no test sees another test's data.
- The integration tests run one at a time, because they share one database.
- The tests connect as the container's admin user, not as `travel_app`, so they don't check database privileges.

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
    ├── TravelManagement.Infrastructure.UnitTests/
    └── TravelManagement.Api.IntegrationTests/
```

Build settings shared by all projects live in [`Directory.Build.props`](Directory.Build.props); every NuGet version is declared once in [`Directory.Packages.props`](Directory.Packages.props) (central package management). Tests use xUnit v3 on Microsoft.Testing.Platform, with Shouldly and NSubstitute.

Architecture tests enforce the dependency rule: Domain references only .NET base libraries, and Application never references Infrastructure, ASP.NET Core or EF Core.

## Project management

Work is planned and tracked in Linear. Every branch and pull request references a Linear issue, for example `feature/cha-12-scaffold-api`.

## License

[MIT](LICENSE)

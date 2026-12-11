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

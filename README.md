# Travel Management API

Backend API for the **Travel Management Platform**, a multi-tenant SaaS that helps travel agencies manage customers, travel packages, bookings, travel documents and payments.

Built with **ASP.NET Core (.NET 10)**, **Clean Architecture**, **Entity Framework Core** and **PostgreSQL (Neon)**.

> **Status:** Phase 1 – Planning & Architecture. Application code starts in Phase 2.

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

Setup instructions will be added when the solution is scaffolded (Phase 2).

## Project management

Work is planned and tracked in Linear. Every branch and pull request references a Linear issue, for example `feature/CHA-12-scaffold-api`.

## License

[MIT](LICENSE)

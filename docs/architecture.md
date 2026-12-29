# Architecture Overview

This document describes the architecture of the **Travel Management Platform**, a multi-tenant SaaS for travel agencies. It covers the system's components, how they communicate, how authentication and tenant isolation work, and where everything is hosted.

The reasoning behind each major choice is recorded in the [Architecture Decision Records](adr/README.md).

Related documents:

- [Database schema](database.md)
- [API conventions](api-conventions.md)

---

## 1. Goals and constraints

| Goal | What it means in practice |
|---|---|
| **Multi-tenant SaaS** | Many travel agencies (tenants) share one deployment. One tenant's data must never be visible to another. |
| **Maintainable** | Clean Architecture, small focused modules, consistent conventions across all three repos. |
| **Secure by default** | Token-based auth, role and permission checks on every endpoint, secrets never in Git. |
| **Extensible** | New travel products (cruises, insurance, ...) can be added without reworking the core. |
| **Zero budget** | Every service runs on a free tier. No paid subscriptions. See [section 8](#8-hosting-and-environments). |

**Non-goals for v1:** microservices, real-time collaboration, offline-first mobile, white-label custom domains per tenant.

---

## 2. System context

```mermaid
flowchart TB
    staff["Agency staff<br/>(Owner, Admin, Manager, Agent, Accountant)"]
    customer["Agency customers<br/>(travelers)"]
    platform["Platform admin"]

    subgraph clients["Client applications"]
        web["travel-management-web<br/>Next.js staff/admin portal"]
        mobile["travel-management-mobile<br/>Expo customer app (Android / iOS)"]
    end

    api["travel-management-api<br/>ASP.NET Core Web API (.NET 10)"]

    subgraph data["Data and external services"]
        db[("Neon PostgreSQL")]
        files[("Object storage<br/>S3-compatible (Backblaze B2)")]
        email["Email provider<br/>(Resend)"]
        pay["Payments<br/>(Stripe, test mode)"]
    end

    staff --> web
    platform --> web
    customer --> mobile
    web -- "HTTPS / JSON (via Next.js BFF)" --> api
    mobile -- "HTTPS / JSON + Bearer token" --> api
    api -- "EF Core + Npgsql" --> db
    api --> files
    api --> email
    api <--> pay
```

Key rules:

1. **The API is the only component that holds business logic and talks to the database.** Web and mobile are presentation layers.
2. **Clients never hold database credentials or provider secrets.**
3. **The three repos are independent.** They share a contract (the OpenAPI document), not code.

---

## 3. Components

### 3.1 Backend API: `travel-management-api`

- **Technology:** ASP.NET Core (.NET 10 LTS), C#, Minimal APIs, Entity Framework Core with Npgsql.
- **Style:** a **modular monolith** with Clean Architecture. One deployable unit, with business modules (Customers, Bookings, Payments, ...) kept in separate feature folders. A module can be extracted into its own service later if there is ever a real need. See [ADR-0011](adr/0011-clean-architecture-modular-monolith.md).

#### Layers

```mermaid
flowchart LR
    Api["Api<br/>(endpoints, middleware,<br/>composition root)"] --> Application
    Api --> Infrastructure
    Infrastructure["Infrastructure<br/>(EF Core, identity, storage,<br/>email, payments)"] --> Application
    Application["Application<br/>(use cases, validation,<br/>DTOs, interfaces)"] --> Domain
    Domain["Domain<br/>(entities, value objects,<br/>domain rules)"]
```

| Layer | Contains | Depends on |
|---|---|---|
| **Domain** | Entities, value objects, enums, domain exceptions, business invariants | Nothing |
| **Application** | Use-case handlers, request/response DTOs, FluentValidation validators, interfaces (`IAppDbContext`, `ICurrentUser`, `IFileStorage`, `IClock`, ...), paging helpers | Domain |
| **Infrastructure** | `AppDbContext`, EF configurations and migrations, interceptors (audit, tenant, soft delete), JWT and password services, storage, email and payment adapters | Application |
| **Api** | Minimal API endpoint groups, exception handling middleware, auth policies, OpenAPI, DI wiring | Application, Infrastructure |

The **dependency rule**: dependencies point inward only. Domain and Application never reference EF Core, ASP.NET Core or any external SDK.

#### Folder structure

```
travel-management-api/
├── src/
│   ├── TravelManagement.Domain/
│   │   ├── Common/            BaseEntity, AuditableEntity, ITenantOwned, ValueObject
│   │   ├── Tenants/  Identity/  Customers/  Packages/  Bookings/  Finance/  Documents/
│   ├── TravelManagement.Application/
│   │   ├── Common/            Interfaces, Paging, Behaviors, Errors
│   │   └── Features/
│   │       └── Bookings/
│   │           ├── CreateBooking/   CreateBookingRequest, Validator, Handler, Response
│   │           └── GetBookings/     GetBookingsQuery, Handler
│   ├── TravelManagement.Infrastructure/
│   │   ├── Persistence/       AppDbContext, Configurations/, Migrations/, Interceptors/
│   │   ├── Identity/          JwtTokenService, RefreshTokenService, PasswordHasher
│   │   ├── Storage/  Email/  Payments/
│   │   └── DependencyInjection.cs
│   └── TravelManagement.Api/
│       ├── Endpoints/         One endpoint group per feature
│       ├── Middleware/        Exception → ProblemDetails, correlation ID
│       └── Program.cs
├── tests/
│   ├── TravelManagement.Domain.UnitTests/
│   ├── TravelManagement.Application.UnitTests/
│   └── TravelManagement.Api.IntegrationTests/   WebApplicationFactory + Testcontainers
├── docs/
├── Directory.Build.props   Directory.Packages.props   global.json
```

#### Main libraries

| Concern | Library | Notes |
|---|---|---|
| ORM | EF Core + `Npgsql.EntityFrameworkCore.PostgreSQL` | `EFCore.NamingConventions` for snake_case |
| Validation | FluentValidation | Free (Apache 2.0) |
| Logging | Serilog | Structured JSON logs |
| Versioning | `Asp.Versioning.Http` | URL segment versioning |
| API docs | `Microsoft.AspNetCore.OpenApi` + Scalar | Scalar UI in Development only |
| Mapping | Hand-written mappings or Mapperly | AutoMapper is now commercially licensed |
| Handlers | Plain interfaces + DI | MediatR is now commercially licensed |
| Testing | xUnit, Shouldly, NSubstitute, Testcontainers | FluentAssertions v8+ is commercially licensed |

**Repository and Unit of Work:** EF Core's `DbContext` already implements both patterns. Handlers use `IAppDbContext` directly. A dedicated repository is added only where it removes real duplication, for example loading a complete `Booking` aggregate.

### 3.2 Web app: `travel-management-web`

- **Audience:** agency staff and the platform admin.
- **Technology:** Next.js (App Router), TypeScript (strict), Tailwind CSS, shadcn/ui, TanStack Query, react-hook-form + zod.
- **Auth:** Backend-for-Frontend (BFF). See [section 5.2](#52-web-backend-for-frontend).

```
src/
├── app/
│   ├── (auth)/login/  signup/  forgot-password/
│   ├── (dashboard)/layout.tsx  bookings/  customers/  packages/  payments/  settings/
│   └── api/auth/...            BFF route handlers (login, refresh, logout)
├── features/                   One folder per business module
│   └── bookings/  components/  hooks/  api/  schemas/  types.ts
├── components/  ui/  layout/  data-table/  forms/
├── lib/  api/ (generated client)  auth/  utils/
└── middleware.ts               Route protection
```

### 3.3 Mobile app: `travel-management-mobile`

- **Audience:** the agency's customers. They view bookings and itineraries, upload passport and visa documents, pay invoices and receive reminders.
- **Technology:** React Native with Expo (development builds + EAS), Expo Router, TypeScript, TanStack Query.
- **Auth:** tokens stored in `expo-secure-store` (iOS Keychain / Android Keystore).

```
src/
├── app/                        Expo Router (file-based navigation)
│   ├── (auth)/login.tsx  accept-invite.tsx
│   └── (tabs)/  home  bookings/  documents/  profile
├── features/  bookings/  documents/  ...
├── components/ui/
├── lib/  api/ (generated client)  auth/  storage/
└── theme/
```

Web and mobile follow the same layering (`app` → `features` → `components` / `lib`), so moving between the two codebases is easy.

---

## 4. Communication

| Concern | Decision |
|---|---|
| Protocol | REST over HTTPS, JSON bodies |
| Versioning | URL segment: `/api/v1/...` |
| Contract | The API publishes an **OpenAPI** document. Web and mobile **generate typed TypeScript clients** from it, so a breaking API change becomes a compile error in the clients. |
| Errors | RFC 9457 **ProblemDetails** for every error response |
| Lists | Server-side paging, sorting, filtering and search with a standard response shape |
| Data fetching | TanStack Query in both clients (caching, retries, background refresh) |

Full details: [API conventions](api-conventions.md).

### Example request flow: a customer views their bookings

```mermaid
sequenceDiagram
    participant M as Mobile app
    participant A as API
    participant D as Neon PostgreSQL

    M->>A: GET /api/v1/me/bookings?page=1<br/>Authorization: Bearer {access token}
    A->>A: Validate JWT, read user_id + tenant_id claims
    A->>A: Check permission bookings.read.own
    A->>D: SELECT ... WHERE tenant_id = @tenant AND customer_id = @customer
    D-->>A: rows
    A-->>M: 200 { items, page, pageSize, totalCount, totalPages }
```

---

## 5. Authentication and authorization

Self-built token authentication on ASP.NET Core. See [ADR-0003](adr/0003-self-built-jwt-authentication.md).

### 5.1 Tokens

| Token | Format | Lifetime | Stored (server) | Stored (client) |
|---|---|---|---|---|
| Access token | Signed JWT | 15 minutes | Not stored | Web: httpOnly cookie via BFF. Mobile: memory + secure store |
| Refresh token | Opaque random 256-bit value | 14 days, sliding | SHA-256 hash only | Web: httpOnly cookie. Mobile: secure store |

Access token claims: `sub` (user ID), `tenant_id`, `role`, `permissions` (or a permissions version), `jti`.

**Refresh token rotation:** each refresh returns a new refresh token and revokes the old one. Tokens belong to a *family*. If a revoked token is used again (a sign of theft), the whole family is revoked and the user must sign in again.

**Passwords:** hashed with ASP.NET Core Identity's `PasswordHasher` (PBKDF2 with a per-password salt). Login attempts are rate-limited, and accounts lock out after repeated failures.

### 5.2 Web: Backend-for-Frontend

```mermaid
sequenceDiagram
    participant B as Browser
    participant N as Next.js server (BFF)
    participant A as API

    B->>N: POST /api/auth/login (email, password)
    N->>A: POST /api/v1/auth/login
    A-->>N: access token + refresh token
    N-->>B: Set-Cookie (httpOnly, Secure, SameSite=Lax)
    B->>N: Page / server action request (cookie sent automatically)
    N->>A: API call with Authorization: Bearer {access token}
    A-->>N: data
    N-->>B: rendered page / JSON
```

The browser never sees a token, so JavaScript (including an XSS payload) can't steal one. See [ADR-0005](adr/0005-web-bff-auth.md).

### 5.3 Mobile

The app calls the API directly with `Authorization: Bearer`. A fetch wrapper refreshes the access token when it gets a `401`, retries the request once, and signs the user out if the refresh fails.

### 5.4 Roles and permissions

| Scope | Role | Typical abilities |
|---|---|---|
| Platform | **PlatformAdmin** | Manage tenants, plans, platform health. Can't see tenant business data by default. |
| Tenant | **Owner** | Everything in the tenant, including billing and deleting the tenant |
| Tenant | **Admin** | Manage staff, settings and all business data |
| Tenant | **Manager** | Manage packages, departures, bookings; view reports |
| Tenant | **Agent** | Manage customers and bookings |
| Tenant | **Accountant** | Invoices, payments, financial reports |
| Tenant | **Customer** | Own profile, own bookings, own documents (mobile app) |

Endpoints are protected by **permissions** (for example `bookings.create`), not role names. Roles are sets of permissions, so a new role can be added without changing endpoint code.

---

## 6. Multi-tenancy

See [ADR-0001](adr/0001-multi-tenant-shared-database.md).

**Model:** one database, one schema, and a `tenant_id` column on every tenant-owned table.

Tenant isolation is enforced in layers, so a single bug can't leak data:

1. **Tenant comes from the token only.** `ICurrentUser.TenantId` is read from the validated JWT. It is never taken from the URL, query string or request body.
2. **EF Core global query filters** add `WHERE tenant_id = @currentTenant` to every query on an `ITenantOwned` entity.
3. **A SaveChanges interceptor** stamps `TenantId` on new entities and rejects changes to entities from another tenant.
4. **Unique constraints and indexes include `tenant_id`**, for example `unique(tenant_id, booking_reference)`.
5. **File storage keys are prefixed** with `tenants/{tenantId}/`, and file downloads always go through an authorized API endpoint.
6. **Automated isolation tests** create two tenants and verify, endpoint by endpoint, that tenant A can't read or change tenant B's data.
7. *(Future)* PostgreSQL row-level security as a database-level backstop.

**Tenant onboarding:** an agency signs up, which creates a `Tenant` and its `Owner` user in one transaction. The Owner invites staff by email. Staff create customers and invite them to the mobile app.

**Platform-level data** (tenants, plans, platform admins) has no `tenant_id` and is only reachable through PlatformAdmin endpoints.

---

## 7. Cross-cutting concerns

| Concern | Approach |
|---|---|
| Validation | FluentValidation in the Application layer; failures return `400` ProblemDetails with an `errors` dictionary |
| Error handling | One exception-handling middleware maps exceptions to ProblemDetails. Stack traces are never returned outside Development. |
| Logging | Serilog structured logs with correlation ID, tenant ID and user ID. Passwords, tokens and document numbers are never logged. |
| Auditing | `CreatedAt/By`, `UpdatedAt/By` set by an EF interceptor; an `audit_logs` table records changes to sensitive entities |
| Soft delete | `IsDeleted` / `DeletedAt` with a global query filter |
| Concurrency | PostgreSQL `xmin` as a concurrency token; conflicts return `409` |
| Sensitive data | Passport and visa numbers encrypted at application level (ASP.NET Core Data Protection); HTTPS everywhere |
| File uploads | Size and type allow-list, content sniffing, random storage keys, private bucket, short-lived download URLs |
| Rate limiting | ASP.NET Core rate limiter on auth endpoints and per tenant |
| Configuration | `appsettings.json` for non-secret defaults; secrets from environment variables / `dotnet user-secrets`; never committed |

---

## 8. Hosting and environments

All services run on free tiers. Limits change over time, so check each provider when signing up. See [ADR-0008](adr/0008-free-tier-hosting.md).

| Component | Service | Free-tier notes |
|---|---|---|
| Database | **Neon** Free | ~0.5 GB storage; scales to zero when idle; database branching |
| API | **Render** Free web service (Docker) | Sleeps after ~15 min idle, so the first request takes 30–60 s |
| Web | **Vercel** Hobby | Free for **non-commercial** use. Move to Cloudflare Pages if the project ever earns money. |
| Mobile | **Expo EAS** Free | Limited builds per month. Android APK distributed via a download link. |
| File storage | **Backblaze B2** | 10 GB free, S3-compatible |
| Email | **Resend** Free | ~3,000 emails/month, 100/day |
| Payments | **Stripe** test mode | No real money; ideal for demos |
| CI/CD | **GitHub Actions** | Unlimited minutes for public repositories |
| Project management | **Linear** Free | ~250 active issues; archive completed issues |

**Known paid limits (not used):** publishing to the Apple App Store or TestFlight needs the Apple Developer Program ($99/year). iOS is tested with Expo Go instead. Google Play needs a one-time $25 fee; the Android APK is shared directly instead.

### Environments

| | Local | Pull request preview | Production |
|---|---|---|---|
| Database | Neon `dev` branch | Throwaway PostgreSQL container in CI (Testcontainers) | Neon `main` branch |
| API | `dotnet run` | CI only | Render |
| Web | `pnpm dev` | Vercel preview deployment | Vercel |
| Mobile | Expo dev server | EAS preview build (on demand) | EAS production build |
| Secrets | `dotnet user-secrets`, `.env.local` | GitHub Environment secrets | GitHub Environment + host secret store |

---

## 9. Repositories and workflow

| Repository | Purpose |
|---|---|
| [travel-management-api](https://github.com/Adheeshadeshan/travel-management-api) | Backend API, database migrations, architecture docs |
| [travel-management-web](https://github.com/Adheeshadeshan/travel-management-web) | Next.js staff/admin portal |
| [travel-management-mobile](https://github.com/Adheeshadeshan/travel-management-mobile) | Expo customer app |

- **Branching:** GitHub Flow. `main` is protected and always deployable; work happens on short-lived branches named after the Linear issue, for example `feature/cha-12-api-scaffold-clean-architecture-solution` (copied from Linear).
- **Commits:** Conventional Commits (`feat(auth): add refresh token rotation (CHA-42)`), squash-merged.
- **Project management:** Linear. Every change starts from a Linear issue with acceptance criteria; Linear moves issues automatically as branches and pull requests progress.
- **Releases:** semantic version tags (`v0.3.0`). Each repo deploys independently.

---

## 10. Testing strategy

| Level | API | Web | Mobile |
|---|---|---|---|
| Unit | xUnit + Shouldly (domain rules, handlers, validators) | Vitest + Testing Library | Jest + React Native Testing Library |
| Integration | `WebApplicationFactory` + Testcontainers PostgreSQL, including tenant isolation tests | n/a | n/a |
| End-to-end | API tests via HTTP | Playwright | Maestro |
| Target | ≥ 80% coverage of Domain and Application | Key components and hooks | Key screens and hooks |

All tests run in GitHub Actions on every pull request, and a failing check blocks the merge.

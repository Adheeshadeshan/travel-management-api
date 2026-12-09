# Architecture Decision Records

An Architecture Decision Record (ADR) captures one important technical decision: the context, what was decided, and the consequences. ADRs explain *why* the system looks the way it does, which code alone can't.

## Rules

- One decision per ADR, numbered in order (`0001`, `0002`, ...), using [the template](template.md).
- ADRs are not edited after they are accepted, apart from fixing typos or updating the status. To change a decision, write a new ADR and mark the old one **Superseded by ADR-XXXX**.
- New ADRs are added in the same pull request as the change they describe, or before it.

Statuses: **Proposed** → **Accepted** → (**Deprecated** | **Superseded**).

## Index

| ADR | Title | Status |
|---|---|---|
| [0001](0001-multi-tenant-shared-database.md) | Multi-tenant SaaS with a shared database | Accepted |
| [0002](0002-client-audiences.md) | Web for staff, mobile for customers | Accepted |
| [0003](0003-self-built-jwt-authentication.md) | Self-built JWT authentication with rotating refresh tokens | Accepted |
| [0004](0004-expo-for-mobile.md) | Expo for the React Native app | Accepted |
| [0005](0005-web-bff-auth.md) | Backend-for-Frontend auth for the web app | Accepted |
| [0006](0006-generic-booking-items.md) | Generic booking items with JSONB details | Accepted |
| [0007](0007-object-storage.md) | S3-compatible object storage for files | Accepted |
| [0008](0008-free-tier-hosting.md) | Free-tier hosting | Accepted |
| [0009](0009-stripe-test-mode.md) | Stripe in test mode for payments | Accepted |
| [0010](0010-minimal-apis.md) | ASP.NET Core Minimal APIs | Accepted |
| [0011](0011-clean-architecture-modular-monolith.md) | Clean Architecture modular monolith and free libraries | Accepted |
| [0012](0012-separate-repos-openapi-clients.md) | Separate repositories connected by an OpenAPI contract | Accepted |

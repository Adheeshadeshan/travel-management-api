# ADR-0003: Self-built JWT authentication with rotating refresh tokens

- **Status:** Accepted
- **Date:** 2026-12-09
- **Linear:** CHA-5

## Context

The web app, the mobile app and the API need authentication with role-based permissions and tenant context. Managed identity providers (Auth0, Clerk, Entra ID) have free tiers, but they limit monthly active users or features, add vendor lock-in, and complicate multi-tenant claims. This is also a portfolio project, where showing a correct, secure implementation has value.

## Decision

Implement authentication in the API:

- **Passwords** hashed with ASP.NET Core Identity's `PasswordHasher` (PBKDF2, per-password salt). Account lockout after repeated failures; rate-limited auth endpoints.
- **Access tokens:** signed JWTs, valid for **15 minutes**, with `sub`, `tenant_id`, `role` and permission claims. Signing keys come from configuration and are never committed.
- **Refresh tokens:** opaque random 256-bit values, valid for **14 days**. Only their SHA-256 hash is stored.
- **Rotation with reuse detection:** every refresh issues a new token and revokes the old one. Tokens share a family; reuse of a revoked token revokes the whole family.
- **Permission-based authorization:** endpoints require permissions (`bookings.create`); roles are seeded sets of permissions.
- A user's `security_stamp` changes on password or role changes, which invalidates existing refresh tokens.

## Consequences

**Positive**
- No external dependency, cost or user limit.
- Full control over tenant and permission claims.
- Demonstrates authentication best practices in the portfolio.

**Negative / trade-offs**
- We own the security of this code. It must be well tested (unit and integration), and reviewed in the P7 security pass.
- Features like social login, MFA and passwordless sign-in must be built ourselves if needed. MFA (TOTP) is a candidate for later.
- Short-lived access tokens can't be revoked instantly; up to 15 minutes of access remains after logout. This is an accepted trade-off.

## Alternatives considered

| Option | Why not chosen |
|---|---|
| Auth0 / Clerk | Free-tier user limits, vendor lock-in, less learning value |
| Microsoft Entra External ID | More setup and configuration than the project needs |
| ASP.NET Core Identity bearer endpoints (`MapIdentityApi`) | Opaque tokens and limited control over claims and refresh rotation |
| Cookie-only sessions | Doesn't suit the mobile app |

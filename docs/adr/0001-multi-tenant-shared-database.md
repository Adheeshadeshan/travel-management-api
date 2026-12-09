# ADR-0001: Multi-tenant SaaS with a shared database

- **Status:** Accepted
- **Date:** 2026-12-09
- **Linear:** CHA-5

## Context

The platform is a SaaS product: many travel agencies sign up and use the same deployment. Each agency's customers, bookings, documents and payments must be invisible to every other agency. Passport data makes a leak especially serious.

Constraints: a single developer, and a zero budget. Neon's free tier provides one project with limited storage and compute, so many separate databases aren't practical.

## Decision

Use **one database and one schema**, with a `tenant_id` column on every tenant-owned table. Isolation is enforced in layers:

1. The tenant is read only from the validated access token (`tenant_id` claim). It is never accepted from the URL, query string or body.
2. EF Core **global query filters** restrict every query on `ITenantOwned` entities to the current tenant.
3. A **SaveChanges interceptor** stamps `TenantId` on new rows and rejects writes to another tenant's rows.
4. Unique constraints and indexes are scoped by `tenant_id`.
5. File storage keys are prefixed with the tenant ID; downloads go through authorized endpoints.
6. **Automated isolation tests** verify that tenant A can't read or change tenant B's data on every endpoint.
7. PostgreSQL row-level security may be added later as a database-level backstop.

Users belong to exactly one tenant in v1 (platform admins have no tenant). Records for another tenant return `404`, not `403`.

## Consequences

**Positive**
- One schema and one migration path; simple operations.
- Fits the Neon free tier.
- Cross-tenant platform reporting is straightforward.
- The standard approach for SaaS at this scale, so it's well understood.

**Negative / trade-offs**
- Isolation depends on application code being correct. This is mitigated by the layered approach and isolation tests.
- A tenant can't have a separate database for compliance reasons without a later migration.
- One very large tenant could affect others' performance ("noisy neighbour"). Indexes that start with `tenant_id` and per-tenant rate limits reduce this.
- A user can't belong to two agencies in v1. A membership table can be added later.

## Alternatives considered

| Option | Why not chosen |
|---|---|
| Schema per tenant | Migrations must run once per schema; EF Core support is awkward; connection pooling is harder |
| Database per tenant | Strongest isolation, but impossible on the free tier and heavy to operate |
| Single-tenant (one agency) | Simpler, but doesn't meet the SaaS goal |

# ADR-0006: Generic booking items with JSONB details

- **Status:** Accepted
- **Date:** 2026-12-09
- **Linear:** CHA-5

## Context

A booking can include many kinds of products: hotel stays, flights, transfers, activities, insurance, and more in future (cruises, rail passes). Each kind has different details. A flight has segments and a PNR; a hotel has a room type and board basis. The business scope requires adding new travel products without major architectural changes.

## Decision

Use one `booking_items` table with:

- **Common, filterable columns:** `type`, `supplier_id`, `start_at`, `end_at`, `quantity`, `unit_cost`, `unit_price`, `currency`, `status`, `supplier_reference`.
- A **`details jsonb`** column for type-specific data.
- In code, a **typed C# model per item type** (e.g. `FlightDetails`, `AccommodationDetails`) serialised into `details` and validated with FluentValidation. The API exposes typed DTOs, not raw JSON.

If one item type later needs its own workflows, reporting or relationships (for example full flight ticketing), it gets **promoted to dedicated tables** in a new ADR.

## Consequences

**Positive**
- New product types need no schema migration.
- Pricing, totals and invoicing work the same way for every item type.
- PostgreSQL `jsonb` can be indexed (GIN) if querying inside details becomes necessary.

**Negative / trade-offs**
- The database can't enforce constraints inside `details`; validation happens in the application.
- Reporting on type-specific fields is harder than with dedicated columns.
- Changing the shape of a details type requires versioning or migrating existing JSON.

## Alternatives considered

| Option | Why not chosen |
|---|---|
| Separate tables per type (flights, hotel_bookings, transfers) | Every new product type needs a migration and new code paths; totals must be aggregated across tables |
| EF Core table-per-hierarchy (one wide table with nullable columns) | Many unused nullable columns; still needs a migration for each new type |
| EF Core table-per-type inheritance | Joins on every read; more complex queries |

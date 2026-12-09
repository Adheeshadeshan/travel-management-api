# ADR-0011: Clean Architecture modular monolith and free libraries

- **Status:** Accepted
- **Date:** 2026-12-09
- **Linear:** CHA-5

## Context

The backend must be maintainable and testable, and able to grow to many business modules. It is built by one developer, and must avoid both a tangled "big ball of mud" and the overhead of microservices. Several popular .NET libraries (MediatR, AutoMapper, FluentAssertions v8+) moved to commercial licences in 2025, which conflicts with the zero-budget constraint.

## Decision

- Use **Clean Architecture** with four projects: Domain, Application, Infrastructure, Api. Dependencies point inward only.
- Deploy as a **modular monolith**: one API, with each business module in its own feature folder (`Features/Bookings`, `Features/Customers`, ...). Modules talk through Application interfaces, not through each other's database tables directly where avoidable.
- Organise the Application layer by **use case** (one folder per request: request, validator, handler, response).
- Use EF Core's `DbContext` (via `IAppDbContext`) instead of generic repositories. Add specific repositories only where they remove real duplication.
- Use only **free, permissively licensed libraries**:

| Need | Choice |
|---|---|
| Request handlers | Plain interfaces + DI (or the MIT-licensed `Mediator` source generator if needed) |
| Mapping | Hand-written mapping methods, or Mapperly (source generator) |
| Validation | FluentValidation |
| Test assertions | Shouldly |
| Mocking | NSubstitute |
| Integration tests | Testcontainers |

## Consequences

**Positive**
- Business logic can be unit tested without a database or web server.
- Clear boundaries; modules can be extracted into services later if ever needed.
- No licence costs or legal uncertainty.

**Negative / trade-offs**
- More projects and files than a single-project API.
- No MediatR pipeline behaviours out of the box; cross-cutting steps (validation, logging) are done with endpoint filters and decorators.
- Hand-written mapping is more code, but it is explicit and easy to debug.

## Alternatives considered

| Option | Why not chosen |
|---|---|
| Microservices | Distributed-system overhead with no benefit for one developer and one database |
| Single-project API | Faster at first, but harder to keep business logic separate and testable as it grows |
| MediatR / AutoMapper / FluentAssertions | Commercial licences since 2025 |

# ADR-0010: ASP.NET Core Minimal APIs

- **Status:** Accepted
- **Date:** 2026-12-09
- **Linear:** CHA-5

## Context

ASP.NET Core supports two ways to define HTTP endpoints: MVC controllers and Minimal APIs. Since .NET 8, Minimal APIs support everything this project needs: route groups, filters, validation hooks, OpenAPI metadata, authorization policies and API versioning.

## Decision

Use **Minimal APIs**, organised by feature:

- Each feature has an endpoint group class, e.g. `BookingEndpoints.MapBookingEndpoints(this IEndpointRouteBuilder app)`, registered from `Program.cs`.
- Groups share the version prefix, authorization requirements and OpenAPI tags: `app.MapGroup("/api/v1/bookings").RequireAuthorization().WithTags("Bookings")`.
- Endpoints stay thin: bind the request, call an Application handler, return `TypedResults`.
- Request validation runs through an endpoint filter that uses FluentValidation and returns ProblemDetails.

## Consequences

**Positive**
- Less ceremony and better performance than controllers.
- `TypedResults` give accurate OpenAPI documentation automatically.
- The modern default for new ASP.NET Core APIs.
- Fits a feature-folder structure well.

**Negative / trade-offs**
- Some developers know controllers better; consistent conventions are needed so endpoint files don't grow messy.
- A few MVC features (model binding conventions, some filters) work differently and need endpoint-filter equivalents.

## Alternatives considered

| Option | Why not chosen |
|---|---|
| MVC controllers | More boilerplate; no real benefit for a JSON-only API |
| FastEndpoints / Carter | Extra third-party dependency for features Minimal APIs now provide |

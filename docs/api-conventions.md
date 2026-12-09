# API Conventions

Every endpoint in `travel-management-api` follows these rules, so the web and mobile apps can rely on one consistent contract. If an endpoint needs to break a rule, record why in its pull request.

See also: [Architecture overview](architecture.md) · [Database schema](database.md)

---

## 1. URLs

- Base path: `/api/v{major}/` — for example `/api/v1/customers`.
- Resources are **plural nouns** in **kebab-case**: `/travel-packages`, `/tour-departures`.
- IDs are UUIDs: `/api/v1/customers/0193c7a2-5b1e-7c3d-9f00-1a2b3c4d5e6f`.
- Nest at most **one level**, and only for things that belong to the parent:
  `/api/v1/bookings/{bookingId}/items`, `/api/v1/travel-packages/{packageId}/itinerary-days`.
- Actions that aren't plain CRUD use a verb sub-resource with `POST`:
  `POST /api/v1/bookings/{id}/confirm`, `POST /api/v1/bookings/{id}/cancel`.
- The signed-in user's own data lives under `/api/v1/me/...` (e.g. `/me/bookings` for customers).
- Health endpoints are unversioned: `/health/live`, `/health/ready`.
- **The tenant is never part of the URL.** It always comes from the access token.

## 2. Versioning

- URL-segment versioning with `Asp.Versioning.Http`. The current version is **v1**.
- Adding fields, endpoints or optional parameters is **non-breaking** and stays in v1.
- Removing or renaming fields, changing types or changing behaviour is **breaking** and requires v2 for the affected endpoints.
- A deprecated version keeps working for at least one mobile release cycle and returns `Deprecation` and `Sunset` headers.

## 3. Methods and status codes

| Operation | Method | Success | Body |
|---|---|---|---|
| List | `GET /resources` | `200` | Paged list |
| Get one | `GET /resources/{id}` | `200` | Resource |
| Create | `POST /resources` | `201` + `Location` header | Created resource |
| Full update | `PUT /resources/{id}` | `200` | Updated resource |
| Partial update | `PATCH /resources/{id}` | `200` | Updated resource (used sparingly) |
| Delete | `DELETE /resources/{id}` | `204` | None |
| Action | `POST /resources/{id}/{action}` | `200` or `202` | Result |

| Error | Status |
|---|---|
| Validation failed | `400 Bad Request` |
| Not signed in / invalid token | `401 Unauthorized` |
| Signed in but not allowed | `403 Forbidden` |
| Not found **or belongs to another tenant** | `404 Not Found` (never `403`, so other tenants' IDs can't be probed) |
| Concurrency conflict, duplicate, invalid state transition | `409 Conflict` |
| Business rule violated (e.g. departure full) | `422 Unprocessable Entity` |
| Rate limit exceeded | `429 Too Many Requests` + `Retry-After` |
| Unexpected error | `500 Internal Server Error` (no internal details) |

## 4. Request and response bodies

- JSON, `camelCase` property names.
- **Successful responses return the resource directly.** There is no `{ success, data }` envelope; HTTP status codes already say whether a request succeeded.
- Request and response models are **DTOs**. Domain entities are never serialised directly.
- `null` fields are included in responses, so clients see a stable shape.
- Enums are strings: `"status": "confirmed"`.
- Dates:
  - Instants: ISO 8601 UTC — `"createdAt": "2026-12-09T08:47:17Z"`.
  - Calendar dates: `"startDate": "2027-03-14"`.
- Money: an object with a decimal number and an ISO 4217 currency code:
  `"total": { "amount": 1250.00, "currency": "USD" }`.
- Update requests include `version` (the row's concurrency token). A stale version returns `409`.

### Example: create a customer

```http
POST /api/v1/customers
Authorization: Bearer eyJhbGciOi...
Content-Type: application/json

{
  "type": "individual",
  "firstName": "Nimal",
  "lastName": "Perera",
  "email": "nimal@example.com",
  "phone": "+94771234567",
  "nationality": "LK"
}
```

```http
HTTP/1.1 201 Created
Location: /api/v1/customers/0193c7a2-5b1e-7c3d-9f00-1a2b3c4d5e6f

{
  "id": "0193c7a2-5b1e-7c3d-9f00-1a2b3c4d5e6f",
  "code": "C-000124",
  "type": "individual",
  "firstName": "Nimal",
  "lastName": "Perera",
  "email": "nimal@example.com",
  "phone": "+94771234567",
  "nationality": "LK",
  "createdAt": "2026-12-09T09:30:00Z",
  "version": "1234"
}
```

### Example: get a customer

```http
GET /api/v1/customers/0193c7a2-5b1e-7c3d-9f00-1a2b3c4d5e6f
```

Returns `200` with the same shape as above, or `404` ProblemDetails if it doesn't exist in the caller's tenant.

## 5. Lists: paging, sorting, filtering, search

Query parameters:

| Parameter | Example | Rules |
|---|---|---|
| `page` | `page=2` | 1-based, default `1` |
| `pageSize` | `pageSize=25` | Default `20`, maximum `100` |
| `sort` | `sort=-createdAt,lastName` | Comma-separated; `-` prefix = descending. Only allow-listed fields. |
| `search` | `search=perera` | Free-text search over the fields documented for each endpoint |
| Field filters | `status=confirmed&travelStartFrom=2027-01-01` | Named parameters per endpoint; ranges use `From`/`To` suffixes |

Unknown sort fields or filters return `400`.

### Example: list customers

```http
GET /api/v1/customers?search=perera&sort=-createdAt&page=1&pageSize=20
```

```json
{
  "items": [
    {
      "id": "0193c7a2-5b1e-7c3d-9f00-1a2b3c4d5e6f",
      "code": "C-000124",
      "firstName": "Nimal",
      "lastName": "Perera",
      "email": "nimal@example.com",
      "createdAt": "2026-12-09T09:30:00Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1,
  "totalPages": 1
}
```

Offset paging is used in v1. Endpoints with very large or fast-changing data (audit logs, notifications) may switch to cursor paging later.

## 6. Errors: ProblemDetails (RFC 9457)

All errors use `Content-Type: application/problem+json`.

| Field | Meaning |
|---|---|
| `type` | URI identifying the error type, e.g. `https://httpstatuses.io/400` or a documented app-specific URI |
| `title` | Short, human-readable summary |
| `status` | HTTP status code |
| `detail` | Explanation for this occurrence (safe to show to users) |
| `instance` | The request path |
| `traceId` | Correlation ID; matches the server logs |
| `errors` | Validation errors only: field → list of messages |
| `code` | Optional machine-readable app code, e.g. `departure_full` |

### Example: validation error

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "instance": "/api/v1/customers",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01",
  "errors": {
    "email": ["'Email' is not a valid email address."],
    "lastName": ["'Last Name' must not be empty."]
  }
}
```

### Example: business rule error

```json
{
  "type": "https://travel-management/errors/departure-full",
  "title": "Departure is full",
  "status": 422,
  "detail": "Only 2 seats are left on this departure; 4 were requested.",
  "code": "departure_full",
  "traceId": "00-..."
}
```

Stack traces and exception messages are never returned outside the Development environment.

## 7. Authentication and authorization

- Send the access token in the header: `Authorization: Bearer <token>`. Tokens are never accepted in query strings.
- The web app's browser code never sees tokens; the Next.js BFF adds the header on the server.
- Auth endpoints:

| Endpoint | Purpose |
|---|---|
| `POST /api/v1/auth/register-tenant` | Agency sign-up: creates tenant + Owner |
| `POST /api/v1/auth/login` | Returns `{ accessToken, accessTokenExpiresAt, refreshToken, refreshTokenExpiresAt }` |
| `POST /api/v1/auth/refresh` | Rotates the refresh token |
| `POST /api/v1/auth/logout` | Revokes the refresh token family |
| `POST /api/v1/auth/accept-invite` | Staff or customer sets a password from an invite link |
| `POST /api/v1/auth/forgot-password`, `/reset-password` | Password reset by email |
| `GET /api/v1/me` | Current user, tenant, roles and permissions |

- Every endpoint requires authentication unless it is explicitly marked anonymous (login, register, refresh, password reset, health).
- Endpoints are protected by **permission policies** (`bookings.create`), not role names.
- **Tenant context comes only from the token's `tenant_id` claim.** A `tenantId` in a request body or query string is ignored, and the API never accepts one.

## 8. Idempotency

`POST` endpoints that move money or create external side effects (payments, refunds, sending invoices) accept an `Idempotency-Key` header (a client-generated UUID).

- The same key within 24 hours returns the original result instead of repeating the operation.
- The same key with a different request body returns `409`.

The mobile app generates a key per payment attempt so that retries on a flaky network can't charge twice.

## 9. Files

- Upload: `POST /api/v1/files` with `multipart/form-data` (`file`, `category`). Returns the file's metadata `{ id, fileName, contentType, sizeBytes }`.
- The API validates size (max 10 MB) and type (allow-list: PDF, JPEG, PNG, WebP), detecting the type from the file contents.
- Download: `GET /api/v1/files/{id}/download` checks permissions and redirects (`302`) to a signed URL valid for 5 minutes.
- Other resources reference files by ID, e.g. `"fileId"` on a travel document.

## 10. Other headers and behaviour

| Topic | Rule |
|---|---|
| Correlation | Clients may send `X-Correlation-Id`; the API echoes it (or generates one) and logs it |
| CORS | Only the configured web origins per environment. Mobile apps aren't affected by CORS. |
| Compression | Response compression enabled for JSON |
| Rate limits | Stricter limits on `/auth/*`; general per-tenant limit; `429` with `Retry-After` |
| Caching | `Cache-Control: no-store` on authenticated responses |
| Time zones | The API works in UTC; clients convert to the tenant's or user's time zone for display |

## 11. OpenAPI and generated clients

- The API generates its **OpenAPI 3.1** document at build time with `Microsoft.AspNetCore.OpenApi`, and serves it at `/openapi/v1.json`. The Scalar UI is available at `/scalar` in Development.
- Every endpoint declares its request type, response types (including ProblemDetails), a summary and its required permission.
- The OpenAPI document is committed in the API repo at `openapi/v1.json` and checked in CI, so contract changes show up clearly in pull request diffs.
- **Web and mobile generate their TypeScript client from that file** (`openapi-typescript` for types + `openapi-fetch` as the client) with `pnpm api:generate`, writing to `src/lib/api/generated/`. Generated files are committed and never edited by hand.
- When the API contract changes, the matching web and mobile issues regenerate the client. Type errors in the clients then show exactly what needs updating.

## 12. Checklist for a new endpoint

- [ ] URL, method and status codes follow sections 1–3.
- [ ] Request and response DTOs; no entities in the API surface.
- [ ] FluentValidation validator for every request body and query.
- [ ] Permission policy applied; tenant comes from the token.
- [ ] Lists support paging, an allow-listed sort and documented filters.
- [ ] Errors return ProblemDetails.
- [ ] OpenAPI metadata (summary, responses) complete; `openapi/v1.json` updated.
- [ ] Unit tests for the handler and validator; integration test including a cross-tenant access attempt.

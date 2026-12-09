# ADR-0005: Backend-for-Frontend auth for the web app

- **Status:** Accepted
- **Date:** 2026-12-09
- **Linear:** CHA-5

## Context

Browser apps that keep JWTs in `localStorage` or JavaScript memory are exposed to token theft through cross-site scripting (XSS). The staff portal handles sensitive data (passports, payments), so stolen tokens would be serious. Next.js includes a server runtime that can act as a small backend for the web app.

## Decision

Use the **Backend-for-Frontend (BFF)** pattern:

- Next.js route handlers (`/api/auth/login`, `/refresh`, `/logout`) call the API's auth endpoints.
- Access and refresh tokens are stored in **httpOnly, Secure, SameSite=Lax cookies**. Browser JavaScript never reads them.
- Server components, server actions and route handlers read the cookie and call the API with `Authorization: Bearer`.
- The BFF refreshes the access token when it expires.
- `middleware.ts` redirects unauthenticated users to the login page.
- State-changing requests from the browser to the BFF are protected against CSRF (SameSite cookies plus origin checks on server actions and route handlers).

## Consequences

**Positive**
- Tokens can't be stolen by injected scripts.
- The API stays a pure token-based API for both clients; it doesn't need cookie handling.
- The API's address can stay private to the Next.js server if desired.

**Negative / trade-offs**
- An extra network hop through the Next.js server.
- Some calls must go through server components, server actions or route handlers instead of calling the API directly from the browser.
- More auth code in the web repo.

## Alternatives considered

| Option | Why not chosen |
|---|---|
| Tokens in `localStorage` | Readable by any XSS payload |
| Tokens in memory only + refresh cookie | Still exposes the access token to scripts; more complex refresh handling in the browser |
| Auth.js (NextAuth) | Adds an abstraction around our own token endpoints without enough benefit |

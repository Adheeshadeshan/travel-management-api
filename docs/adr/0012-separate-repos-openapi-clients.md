# ADR-0012: Separate repositories connected by an OpenAPI contract

- **Status:** Accepted
- **Date:** 2026-12-09
- **Linear:** CHA-5

## Context

The project requires three separate GitHub repositories (API, web, mobile), each with its own workflow and deployment. Without a shared codebase, API request and response types could drift out of sync between the API and the two TypeScript clients.

## Decision

- Keep **three independent repositories**, each with its own README, CI pipeline, environment configuration and release cycle.
- The **API's OpenAPI 3.1 document** is the contract. It is generated from the code and committed to `openapi/v1.json` in the API repo.
- Web and mobile **generate typed TypeScript clients** from that document (`openapi-typescript` + `openapi-fetch`) using `pnpm api:generate`. Generated code is committed and never edited by hand.
- Cross-repo changes are coordinated in Linear: an API issue that changes the contract is linked to the web and mobile issues that consume it.

## Consequences

**Positive**
- Repos and deployments stay fully independent, as required.
- Breaking API changes become TypeScript compile errors in the clients.
- Contract changes are visible as diffs to `openapi/v1.json` in API pull requests.

**Negative / trade-offs**
- Client regeneration is a manual step per repo (can be automated later with a scheduled workflow).
- No sharing of non-API code (e.g. validation schemas, UI components) between web and mobile.

## Alternatives considered

| Option | Why not chosen |
|---|---|
| Monorepo (Nx / Turborepo) | Easier code sharing, but conflicts with the three-repository requirement |
| Shared npm package for types | Needs publishing and versioning; generated clients achieve the same with less setup |
| Hand-written client types | Drift between API and clients is likely |

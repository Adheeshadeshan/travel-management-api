# ADR-0008: Free-tier hosting

- **Status:** Accepted
- **Date:** 2026-12-09
- **Linear:** CHA-5

## Context

The project has **no budget** for subscriptions. All environments must run on free tiers, while still looking and behaving like a professional deployment for the portfolio. Each part (API, web, mobile) must deploy independently.

## Decision

| Component | Service | Notes |
|---|---|---|
| Database | **Neon** Free | `main` branch = production, `dev` branch = development, short-lived branches for PRs |
| API | **Render** Free web service, deployed as a **Docker** image | Container keeps the API portable to any host |
| Web | **Vercel** Hobby | Preview deployment per pull request |
| Mobile | **Expo EAS** Free | Android APK for the public demo |
| CI/CD | **GitHub Actions** | Free and unlimited for public repositories |
| Files | **Backblaze B2** | See ADR-0007 |
| Email | **Resend** Free | Transactional email (invites, reminders) |
| Error monitoring | **Sentry** Developer (optional) | |

Free-tier limits are documented in the [architecture overview](../architecture.md#8-hosting-and-environments), and checked again before each deployment phase.

## Consequences

**Positive**
- Zero running cost.
- Each component deploys independently from its own repository.
- Docker packaging means the API can later move to Azure, AWS or a VPS without code changes.

**Negative / trade-offs**
- **Cold starts:** Render's free service sleeps after about 15 minutes idle; the first request can take 30–60 seconds. The web app shows a "waking up the server" state, and the README explains it.
- **Neon** auto-suspends idle compute, which adds a small delay to the first query.
- **Vercel Hobby is for non-commercial use.** If the product ever earns revenue, the web app must move to a paid plan or to Cloudflare Pages.
- **iOS distribution** via the App Store or TestFlight needs a paid Apple account and is out of scope.
- Free-tier terms can change; the providers are deliberately replaceable.

## Alternatives considered

| Option | Why not chosen |
|---|---|
| Azure App Service F1 | 60 CPU minutes per day and no "always on"; tight for an API |
| Fly.io | No longer has a free allowance for new accounts |
| Koyeb free instance | Viable alternative to Render; kept as a backup option |
| Self-hosting on a VPS | Costs money and needs server maintenance |

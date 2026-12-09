# Contributing

This repository is part of the **Travel Management Platform** (API, web and mobile repositories). The same workflow applies to all three.

## Workflow

1. **Start from a Linear issue.** Every change has a Linear issue (`CHA-123`) with acceptance criteria. Large features are planned in Linear before any code is written.
2. **Create a branch from `main`** named after the issue:

   | Linear label on the issue | Branch name |
   |---|---|
   | Feature (or no type label) | `feature/cha-123-issue-title` |
   | Bug | `bug/cha-123-issue-title` |
   | Improvement (refactoring, config, dependencies, CI) | `improvement/cha-123-issue-title` |
   | docs | `docs/cha-123-issue-title` |

   Don't type branch names by hand: open the issue in Linear and press **Ctrl/Cmd + Shift + .** (*Copy git branch name*). The format is `{label}/{issue-identifier}-{issue-title}`, configured in Linear's GitHub integration settings. The issue ID in the name lets Linear link the branch and move the issue automatically.

3. **Commit using [Conventional Commits](https://www.conventionalcommits.org/):**

   ```
   <type>(<optional scope>): <short summary>

   feat(bookings): add booking cancellation endpoint
   fix(auth): reject reused refresh tokens
   docs(adr): add ADR-0013 for notification channels
   ```

   Types: `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, `revert`.
   Mark breaking changes with `!` (`feat(api)!: ...`) and a `BREAKING CHANGE:` footer.

4. **Open a pull request** to `main`:
   - The PR title follows Conventional Commits; it becomes the squash commit message.
   - Fill in the PR template and include `Closes CHA-123`.
   - Keep PRs small and focused on one issue.
5. **Merge** once CI passes and review comments are resolved. PRs are **squash-merged**, and the branch is deleted automatically.

## Rules for `main`

`main` is protected and always deployable:

- No direct pushes, force-pushes or deletion.
- Changes arrive only through pull requests.
- Linear history (squash merges only).
- All review conversations must be resolved.
- CI checks must pass (enabled once CI workflows exist).

## Code quality

- Follow `.editorconfig` and the repository's linters and formatters.
- Add or update tests for every behaviour change.
- Update documentation (README, `docs/`, ADRs) when behaviour or architecture changes.
- See the platform [architecture](https://github.com/Adheeshadeshan/travel-management-api/blob/main/docs/architecture.md) and [API conventions](https://github.com/Adheeshadeshan/travel-management-api/blob/main/docs/api-conventions.md).

## Secrets and personal data

- **Never commit secrets**: connection strings, API keys, JWT signing keys, `.env` files. Use `dotnet user-secrets`, `.env.local` (git-ignored) or GitHub secrets.
- Secret scanning with push protection is enabled and blocks pushes that contain known secret formats.
- Never put real personal data (names, passport numbers, payment details) in code, tests, fixtures, issues or screenshots. Use obviously fake data.

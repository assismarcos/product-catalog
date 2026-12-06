# T62 — CI workflow

- Phase: after delivery (requested by the developer)
- Estimate: 15 min
- Depends on: T61
- Runs in parallel with: —
- Agent: main session
- Design: DD-04 §5 (quality gates), ADR-0008

## Goal
Run every quality gate on GitHub Actions for each push to `main` or a task branch and for each pull request to `main`.

## Changes
- `.github/workflows/ci.yml` with three parallel jobs:
  - **Backend:** restore, build with warnings as errors, `dotnet format --verify-no-changes`, unit tests, integration tests (Testcontainers uses the runner's Docker).
  - **Frontend:** `npm ci`, tests, lint (fails if the auto-fix changed a file), type-check and build.
  - **Docker images:** builds the API and web images; nothing is pushed to a registry.
- Action versions checked against the action repositories' tags: `actions/checkout@v7`, `actions/setup-dotnet@v6`, `actions/setup-node@v7`.
- Deployment (CD) stays out: there is no target environment.

## Scope — files you may create or change
- `.github/workflows/ci.yml`
- `README.md` (CI section and badge), `DECISIONS.md` (next steps), `docs/improvements.md` (operations), `CLAUDE.md` (repository layout), `docs/tasks/README.md`, this file

## Tests to write first (red)
- None locally; the workflow is verified by its first run on GitHub after the push.

## Definition of done
- [ ] The workflow runs green on GitHub for the task branch
- [ ] Only files inside Scope changed
- [ ] One commit `[T62] <summary>` when the developer asks; merge into `main`, push the branch and `main`
- [ ] Short report: files changed, decisions taken

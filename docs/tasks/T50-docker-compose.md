# T50 — Docker Compose and Dockerfiles

- Phase: 5 — Delivery
- Estimate: 15 min
- Depends on: T12, T41, T42
- Runs in parallel with: —
- Agent: main session
- Design: DD-04 §2 and §4

## Goal
One command starts db, api and web with seeded data and health checks.

## Context
- Spec: AC-13 and "straightforward local startup"
- Design: DD-04 §2 (compose sketch, images, health checks, nginx proxy), §4 (configuration and secrets)
- ADRs: ADR-0003
- The API image installs `curl` in its runtime stage because the compose health check uses it and the `aspnet` image does not include it.

## Scope — files you may create or change
- `docker-compose.yml`, `.env.example`
- `backend/Dockerfile`, `backend/.dockerignore`
- `frontend/Dockerfile`, `frontend/nginx.conf`, `frontend/.dockerignore`

## Out of scope
- Application code; CI pipelines (improvements.md)

## Tests to write first (red)
- Manual check from a clean clone with only `.env` created from `.env.example`: `docker compose up --build` → storefront at http://localhost:8080 shows the seeded tree; `/admin` can create and move a category; http://localhost:5080/health is 200; `docker compose down -v` resets the data.

## Definition of done
- [ ] Manual check above passes
- [ ] Containers run as non-root where the image allows it; no secret in any committed file
- [ ] Only files inside Scope changed
- [ ] One commit `[T50] <summary>`; merge into `main`, push the branch and `main`
- [ ] Short report: files changed, decisions taken, open questions

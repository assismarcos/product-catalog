# 0009 — Ship without authentication; separate admin endpoints so it can be added later

- Status: Accepted
- Date: 2026-12-06

## Context
The brief describes two personas (Bob as admin, customers) but does not ask for login. Building authentication well (users, hashing, tokens, roles, UI) would consume a large part of the 3–4 hour timebox and is not where the challenge is evaluated.

## Decision
No authentication in this version. Admin writes and storefront reads are separate controller actions in the API (POST/PUT/DELETE vs. GET) and separate routes in the SPA (`/admin` vs `/`). `DECISIONS.md` states clearly that the admin is open and must not be deployed like this.

## Alternatives considered
- JWT with a seeded admin user — doable, but ~1 hour of work outside the evaluated scope.
- Basic auth or an API key on the admin actions — quick, but a half-measure that still needs secret handling and UI; better to be explicit that it is cut.
- External identity provider (Entra ID, Auth0) — the right production answer, needs accounts and configuration a reviewer cannot run.

## Consequences
- Positive: time goes to the tree rules, tests and UI.
- Negative / accepted trade-offs: anyone who can reach the app can edit the catalog. Adding auth later is an `[Authorize(Policy = "Admin")]` attribute on the write actions plus a login in the SPA (production-readiness item #1).

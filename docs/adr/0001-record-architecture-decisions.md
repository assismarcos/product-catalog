# 0001 — Record architecture decisions

- Status: Accepted
- Date: 2026-12-06

## Context
The brief asks for a `DECISIONS.md` with assumptions, trade-offs and cuts, and a 60-minute follow-up where decisions are discussed. AI tools will write a large share of the code, so the reasoning has to live somewhere the reviewer (and the AI) can read before touching code.

## Decision
Keep one short ADR per decision that had a real alternative, in `docs/adr/`, using the template in `0000-template.md`. `DECISIONS.md` at the root is the reviewer-facing summary and links to the ADRs.

## Alternatives considered
- Only `DECISIONS.md` — fine for reviewers, but it grows into an unstructured list and is hard to cite from code (`// ADR-0004`).
- Wiki or external tool — not part of the repository the reviewer receives.

## Consequences
- Positive: decisions are citable, reviewable in PRs and easy to walk through in the follow-up.
- Negative / accepted trade-offs: a few extra small files; ADRs must be kept in sync with `DECISIONS.md`.

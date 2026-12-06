# T51 — README and DECISIONS

- Phase: 5 — Delivery
- Estimate: 15 min
- Depends on: T30, T50
- Runs in parallel with: —
- Agent: main session
- Design: ADR-0001, ADR-0010, improvements.md, `docs/genai/`

## Goal
Write the reviewer-facing documents the brief asks for.

## Context
- The brief asks for a README with setup instructions and a DECISIONS.md with assumptions, trade-offs, cuts and how AI tools were used, plus next steps and production readiness for the follow-up.
- Sources: ADRs, improvements.md (gaps, cuts, future work, production readiness), `docs/genai/` (prompts, workflow, review log).

## Scope — files you may create or change
- `README.md`: what it is, prerequisites (Docker; .NET 10 SDK or later and Node 22 for local runs), run with Docker, run locally, run tests, URLs, project layout, screenshots
- `DECISIONS.md`: assumptions, trade-offs, what was cut, how AI was used, next steps, production readiness (summaries that link to the ADRs and improvements.md)
- `docs/genai/**` (`03-review-log.md` with the AI mistakes caught in review)
- `docs/screenshots/**`

## Out of scope
- Code changes

## Tests to write first (red)
- Follow the README on a clean clone; every command works as written.

## Definition of done
- [ ] Every command in the README was run as written
- [ ] DECISIONS.md and the ADRs say the same thing
- [ ] Only files inside Scope changed
- [ ] One commit `[T51] <summary>`; merge into `main`, push the branch and `main`
- [ ] Short report: files changed, open questions

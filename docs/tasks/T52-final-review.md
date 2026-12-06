# T52 — Final review

- Phase: 5 — Delivery
- Estimate: 10 min
- Depends on: all other tasks
- Runs in parallel with: —
- Agent: main session (high effort)
- Design: `CLAUDE.md`, all ADRs, `docs/spec/user-stories.md`

## Goal
Check the delivered repository as a reviewer would, before it is shared.

## Context
- The review is a checklist, not new work: small fixes are allowed in this task; anything larger becomes a note in DECISIONS.md.

## Scope — files you may create or change
- Small fixes anywhere, each listed in the report; `docs/genai/03-review-log.md`

## Out of scope
- New features or refactors

## Tests to write first (red)
- None. Checks:
  - every acceptance criterion has at least one passing test that cites it (`// AC-n`)
  - all gates from DD-04 §5 pass on a clean clone; `docker compose up --build` works
  - no rule from `CLAUDE.md` is broken (dependencies point inward, no hard-coded hex in components, no secrets, no TODOs, comments say why)
  - README, DECISIONS.md, ADRs and api.md agree with the code

## Definition of done
- [ ] Checks above done and listed in the report
- [ ] One commit `[T52] <summary>`; merge into `main`, push the branch and `main`; tag `phase-5-delivery`, pushed
- [ ] Short report: what was checked, what was fixed, what is left

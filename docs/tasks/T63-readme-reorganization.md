# T63 — README reorganization

- Phase: after delivery (requested by the developer)
- Estimate: 15 min
- Depends on: T62
- Runs in parallel with: —
- Agent: main session
- Design: —

## Goal
Make the README the single entry point for a reviewer, and fold the documentation index into it.

## Changes
- `README.md` reorganized: summary, run it from scratch, demo data, stop and reset, troubleshooting, two-minute tour, how the challenge requirements are met, user stories, tech stack, architecture and key decisions, API, tests, running without Docker, repository layout, documentation (reading order), AI-assisted development, requirements traceability, future improvements.
- `docs/README.md` removed: its reading order is now the README's "Documentation" section.

## Scope — files you may create or change
- `README.md`, `docs/README.md` (deleted), `docs/tasks/README.md`, this file

## Tests to write first (red)
- None (documentation). Every command, URL, count and UI text in the README is checked against the code and the last test runs.

## Definition of done
- [ ] No link points to `docs/README.md`
- [ ] Only files inside Scope changed
- [ ] One commit `[T63] <summary>` when the developer asks; merge into `main`, push the branch and `main`

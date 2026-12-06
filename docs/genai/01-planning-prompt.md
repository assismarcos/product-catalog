# 01 — Planning prompt

The design and planning in `docs/` (spec, architecture, ADRs, design docs, tasks) and the UI layouts were produced with Claude Code before any application code, then reviewed and edited by the developer. This is the prompt used (translated from Portuguese and lightly condensed).

> Based on the attached PDF, act as a full-stack developer experienced in Vue, SQL Server, .NET 10 / latest C#, Docker, unit tests and integration tests (use Testcontainers for integration tests), and:
> - Design an easy-to-use UI, responsive across devices, that lets the user perform the operations in the PDF. Show an example layout.
> - Design the project architecture to meet all minimum requirements (you may add or change items, as the document allows).
> - Design the database.
> - Suggest improvements or identify items missing from the PDF, which is intentionally open-ended, but don't overdo it.
> - Suggest future improvements.
> - Remember the application must be simple: beware of over-engineering.
> - Use a layered structure with Docker, and organize the documentation in `docs/` with `adr`, `design`, `genai`, `spec` and `tasks` folders.
> - For the layout, follow `DESIGN-hp.md`.
> - Save the layouts (mobile and web) in a separate folder.

The prototypes were later moved into the repository at [`docs/ui-prototypes/`](../ui-prototypes).

## Inputs given to the model
- *Aleyant – Full Stack Engineering Challenge* PDF (requirements and sample JSON)
- `DESIGN-hp.md` (design tokens and component rules)

## What the developer checked in the output
- Every PDF requirement maps to an acceptance criterion (`docs/spec/user-stories.md`).
- Interpretations of ambiguous rules are explicit (global name uniqueness, OR filter with descendants, level counting, no-cascade delete).
- Scope fits the timebox: optional cuts are listed with their cost in `docs/tasks/README.md`.
- The API style follows the developer's preference: controllers instead of Minimal APIs (ADR-0006).
- The UI library follows the developer's choice: the brief welcomes UI libraries, so the frontend uses Element Plus themed from `DESIGN-hp.md` (ADR-0007). PrimeVue 5 was ruled out for its license key requirement and Vuetify for its Material look.

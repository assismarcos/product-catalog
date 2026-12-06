# 02 — AI-assisted workflow

How Claude Code is used to build the app ([ADR-0010](../adr/0010-spec-driven-ai-assisted-workflow.md)). This file feeds the "how you used AI tools" section of `DECISIONS.md`.

## Steps
1. **Spec and design first** (this folder's siblings). AI drafts, the developer edits and approves.
2. **One task file at a time** (`docs/tasks/`). The prompt for each task is: "Implement `docs/tasks/Txx-....md`. Read the linked design doc and ADRs first. Write the listed tests first, see them fail, then implement. Touch only the files in Scope."
3. **Review every diff** before it is merged: rules match the design doc, tests assert the right thing (not just pass), no unused abstractions, no secrets.
4. **Run the gates** (`dotnet build`, unit + integration tests, `npm run test/lint/build`) after each task.
5. **Log** prompts that mattered, AI mistakes caught in review and how they were fixed in `03-review-log.md` (created during implementation).

## Where AI is most and least trusted
| Area | Trust | Why |
| --- | --- | --- |
| Scaffolding, EF configurations, DTOs, CSS from tokens | High, quick review | Mechanical and easy to verify by building/running |
| Tree rules (depth, height, cycles), seed parsing | Low, line-by-line review + boundary tests at 9/10/11 | Off-by-one errors are likely and costly |
| Integration test fixtures (Testcontainers, Respawn) | Medium | API changes across versions; verify against current package docs |
| Error mapping and HTTP codes | Medium | Must match `api.md` exactly |

## Guardrails
- The working rules for the AI (architecture, tests, comments, workflow) are in the root `CLAUDE.md`, which Claude Code loads in every session.
- Claude commits on the task branch, merges into `main` and pushes only when the developer has asked for it, with the developer's git identity, in the format of "Git history" in `CLAUDE.md`. The developer reviews each task before the next one starts.
- No package is added unless an ADR or design doc lists it.
- Versions (packages, images) are checked against official sources at implementation time, not taken from model memory.

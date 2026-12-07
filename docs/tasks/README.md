# Tasks — implementation plan

One file per unit of work. Each file has the same sections: header (phase, estimate, dependencies, what it can run in parallel with, who runs it, design references), Goal, Context, Scope (the only files it may touch), Out of scope, Tests to write first (red) and Definition of done.

## Backlog

| Task | Phase | Estimate | Depends on | Parallel with |
| --- | --- | --- | --- | --- |
| [T00](T00-solution-scaffold.md) Solution, tooling and frontend scaffold | 0 Foundation | 20 min | — | — |
| [T01](T01-contracts.md) Contracts: entity shapes, ports, DTOs, Result and errors | 0 Foundation | 20 min | T00 | — |
| [T10](T10-domain.md) Domain: Category, CategoryTree, Product | 1 Core | 25 min | T01 | T40 |
| [T11](T11-persistence-and-seed.md) Persistence, migration, repositories, seed | 1 Core | 30 min | T10 | T40 |
| [T12](T12-api-host.md) API host: composition root, error mapping, health, OpenAPI | 1 Core | 20 min | T11 | T40 |
| [T20](T20-category-service-and-endpoints.md) Categories: service and endpoints | 2 Features | 25 min | T12 | T21 |
| [T21](T21-product-service-and-endpoints.md) Products: service and endpoints | 2 Features | 25 min | T12 | T20 |
| [T30](T30-api-integration-tests.md) API integration tests | 3 Verification | 25 min | T20, T21 | T41 or T42 |
| [T40](T40-frontend-base.md) Frontend base | 4 UI | 20 min | T01 | T10, T11 or T12 |
| [T41](T41-storefront-ui.md) Storefront UI | 4 UI | 30 min | T21, T40 | T42 or T30 |
| [T42](T42-admin-ui.md) Admin UI | 4 UI | 35 min | T20, T21, T40 | T41 or T30 |
| [T50](T50-docker-compose.md) Docker Compose | 5 Delivery | 15 min | T12, T41, T42 | — |
| [T51](T51-readme-and-decisions.md) README and DECISIONS | 5 Delivery | 15 min | T30, T50 | — |
| [T52](T52-final-review.md) Final review | 5 Delivery | 10 min | all | — |
| [T60](T60-review-adjustments.md) Review adjustments | After delivery | 20 min | T52 | — |
| [T61](T61-fixed-header-and-larger-seed.md) Fixed header and larger seed | After delivery | 30 min | T60 | — |
| [T62](T62-ci-workflow.md) CI workflow | After delivery | 15 min | T61 | — |
| [T63](T63-readme-reorganization.md) README reorganization | After delivery | 15 min | T62 | — |
| [T64](T64-dd01-diagram-fix.md) DD-01 diagram fix | After delivery | 5 min | T63 | — |

```mermaid
flowchart LR
  T00 --> T01 --> T10 --> T11 --> T12 --> T20 & T21
  T20 & T21 --> T30
  T01 --> T40
  T21 & T40 --> T41
  T20 & T21 & T40 --> T42
  T12 & T41 & T42 --> T50
  T30 & T50 --> T51 --> T52
```

## Timebox

The estimates add up to about 5 h 15 min of implementation, above the suggested 3–4 hours; the planning in `docs/` was done before the clock started. Running two independent tasks at a time shortens the wall-clock time but not the review effort. To land closer to the timebox, cut in this order (about 1 hour saved), and record each cut in `DECISIONS.md`:

1. Search box on the storefront (15 min)
2. Product "Move" shortcut, since Edit can already change the category (10 min)
3. Frontend specs beyond `useCategoryTree` and `http` (15 min)
4. Mobile admin drill-down, keeping the stacked layout (20 min)

## Parallel work

At most two tasks run at the same time, and only when the table above says they are independent. A task that runs beside the main session goes to a subagent in its own git worktree, so branches never share a working copy.

| Pair | Why the files do not clash |
| --- | --- |
| T10 / T11 / T12 with T40 | Backend tasks touch only `backend/`; T40 touches only `frontend/`. T40 needs nothing but the contracts in api.md. |
| T20 with T21 | T01 already created both service shapes and registered them in `AddApplication()`, and T12 owns `Program.cs` and `Http/**`. T20 writes `CategoryService.cs` and `CategoriesController.cs` (including `GET /api/categories/tree`); T21 writes `ProductService.cs` and `ProductsController.cs`. Separate unit test folders. |
| T41 with T42 | Separate views and components; both only read `api/**`, `composables/**` and `styles/**`, which belong to T40. |
| T30 with T41 or T42 | Backend tests versus frontend files. |

If a task needs a file owned by another task, it stops and reports instead of editing it.

## Git flow

Each task runs on its own branch named after it (`feat/T10-domain`), with one commit per task (tests written and seen failing first, then the code, committed together), and is merged into `main` with `--no-ff`. The task's branch, `main` and any new tag are pushed when the task is done. A phase ends with a tag on `main` (`phase-0-foundation` … `phase-5-delivery`), set by the last task of the phase. Commit format and the rest of the rules are in "Git history" in the root `CLAUDE.md`.

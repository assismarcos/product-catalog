# T40 — Frontend base: theme, shell, API client and tree composable

- Phase: 4 — UI
- Estimate: 20 min
- Depends on: T01 (the TypeScript types mirror the records in api.md)
- Runs in parallel with: T10, T11 or T12
- Agent: subagent in its own worktree, or main session
- Design: DD-03 §2, §4, §6, ADR-0007, `docs/DESIGN-hp.md`

## Goal
Set up the page tokens and the Element Plus theme from DESIGN-hp.md, the app shell (utility strip, nav, footer), routing, the fetch wrapper with ProblemDetails handling, the typed API modules for every endpoint in api.md, and `useCategoryTree`.

## Context
- Spec: AC-4, AC-5 (client mirror of the tree rules), AC-9, AC-12
- Design: DD-03 §2 (token mapping), §4 (structure, style loading order, live tree), §6 (tests); prototypes `docs/ui-prototypes/assets/element-theme.css` and `layout.css` are the starting point
- ADRs: ADR-0007 (Element Plus, no Pinia, fetch wrapper)
- The backend does not need to be running: tests mock `fetch` or the `api/` modules.

## Scope — files you may create or change
- `frontend/src/styles/**` (`tokens.css`, `element-theme.css`, `base.css`)
- `frontend/src/main.ts`, `App.vue`, `router/index.ts` (routes `/` and `/admin`, lazy-loaded views)
- `frontend/src/views/AdminView.vue` (placeholder until T42; `StorefrontView.vue` stays the T00 placeholder until T41)
- `frontend/src/api/**` (`http.ts`, `types.ts`, `categories.ts`, `products.ts`), `frontend/src/composables/**` (`useCategoryTree.ts`, `useAsync.ts`)
- `frontend/vite.config.ts` (dev proxy `/api` → `http://localhost:5080`), `frontend/index.html` (Manrope font link)
- their specs under `src/**/__tests__/`

## Out of scope
- Storefront and admin screens (T41, T42); new npm packages beyond T00

## Tests to write first (red) — from DD-03 §6
- `useCategoryTree.spec.ts`: descendants, level, height, path, `canMove` at the 10-level boundary (AC-4, AC-5)
- `http.spec.ts`: a ProblemDetails response becomes an `ApiError` with `status`, `code` and field `errors`

## Definition of done
- [ ] Tests above written first and seen failing, then passing
- [ ] `npm run lint` and `npm run build` clean; no hex colors outside `styles/`
- [ ] Only files inside Scope changed
- [ ] One commit `[T40] <summary>` (tests and code together); merge into `main`, push the branch and `main`
- [ ] Short report: files changed, tests added, decisions taken, open questions

# T41 — Storefront UI

- Phase: 4 — UI
- Estimate: 30 min
- Depends on: T21, T40
- Runs in parallel with: T42 or T30
- Agent: subagent in its own worktree, or main session
- Design: DD-03 §3 (Storefront), §5, §6; prototype `docs/ui-prototypes/storefront.html`

## Goal
Build the storefront: `el-tree` filter with checkboxes (a checked parent checks its subtree), chips for the top-most checked categories, product grid, search, empty state, details `el-drawer` (side panel on desktop, full screen on mobile) and the mobile filter drawer. Reload the tree when the tab becomes visible again.

## Context
- Spec: AC-9, AC-10, AC-11, AC-12
- Design: DD-03 §3 (layout per breakpoint, chip and request rules), §5 (accessibility), §6 (tests)
- ADRs: ADR-0007
- Contracts: `api/categories.ts`, `api/products.ts`, `useCategoryTree`, `useAsync`, theme (T40)

## Scope — files you may create or change
- `frontend/src/views/StorefrontView.vue`
- `frontend/src/components/CategoryFilter.vue`, `ProductCard.vue`, `ProductDetailDrawer.vue`
- their specs under `src/**/__tests__/`

## Out of scope
- Admin screens (T42); changes to `api/**`, `composables/**` or `styles/**` (T40; report if one is needed)

## Tests to write first (red) — from DD-03 §6
- `StorefrontView.spec.ts`: checking a parent requests its id and shows its products; clearing the filter shows all (AC-10)
- `ProductDetailDrawer.spec.ts`: renders the category path, price range and description (AC-11)

## Definition of done
- [ ] Tests above written first and seen failing, then passing
- [ ] Checked at 360 px, 768 px and 1280 px against the prototype (AC-12)
- [ ] `npm run lint` and `npm run build` clean
- [ ] Only files inside Scope changed
- [ ] One commit `[T41] <summary>` (tests and code together); merge into `main`, push the branch and `main`
- [ ] Short report: files changed, tests added, decisions taken, open questions

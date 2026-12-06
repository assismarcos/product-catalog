# T42 — Admin UI

- Phase: 4 — UI
- Estimate: 35 min
- Depends on: T20, T21, T40
- Runs in parallel with: T41 or T30
- Agent: subagent in its own worktree, or main session
- Design: DD-03 §3 (Admin), §5, §6; prototype `docs/ui-prototypes/admin.html`

## Goal
Build the admin master–detail screen with category create / rename / move / delete and product create / edit / move / delete, using `el-dialog` + `el-form` rules, `ElMessageBox` for confirmations and blocked deletes, and `ElMessage` for success. Map server error codes to form fields.

## Context
- Spec: AC-1 to AC-8, AC-12
- Design: DD-03 §3 (dialogs and their rules, error-code mapping), §5, §6
- ADRs: ADR-0007
- Contracts: `api/**`, `useCategoryTree` (`canMove` with the reason for each disabled target), theme (T40)

## Scope — files you may create or change
- `frontend/src/views/AdminView.vue`
- `frontend/src/components/CategoryFormDialog.vue`, `MoveCategoryDialog.vue`, `ProductFormDialog.vue`, `MoveProductDialog.vue`
- their specs under `src/**/__tests__/`
- Added with the developer's OK: `frontend/vitest.config.ts` (T00) inlines `element-plus` in tests. Without it, `el-form` validation never runs under Vitest, so the price rule test could not fail or pass for the right reason.

## Out of scope
- Storefront (T41); changes to `api/**`, `composables/**` or `styles/**` (T40; report if one is needed)

## Tests to write first (red) — from DD-03 §6
- `MoveCategoryDialog.spec.ts`: disables the category itself, its descendants and too-deep targets, each with its reason (AC-4, AC-5)
- `ProductFormDialog.spec.ts`: code auto-filled from the name until edited; `priceMax < priceMin` shows an error (AC-7)
- `CategoryFormDialog.spec.ts`: `category.name_taken` from the server shows under the name field (AC-2)

## Definition of done
- [ ] Tests above written first and seen failing, then passing
- [ ] Checked at 360 px, 768 px and 1280 px against the prototype (AC-12)
- [ ] `npm run lint` and `npm run build` clean
- [ ] Only files inside Scope changed
- [ ] One commit `[T42] <summary>` (tests and code together); merge into `main`, push the branch and `main`; tag `phase-4-ui` after both T41 and T42, pushed
- [ ] Short report: files changed, tests added, decisions taken, open questions

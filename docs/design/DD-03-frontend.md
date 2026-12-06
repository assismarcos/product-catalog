# DD-03 — Frontend (storefront and admin UI)

- Status: Approved
- Spec: docs/spec/user-stories.md (AC-1 to AC-12)
- Related ADRs: ADR-0007
- Visual reference: [`docs/DESIGN-hp.md`](../DESIGN-hp.md). Interactive prototypes: [`docs/ui-prototypes/`](../ui-prototypes) (`index.html`, `storefront.html`, `admin.html`).

## 1. Goal and scope
A responsive Vue SPA with two routes:
- `/` storefront: tree with multi-select, product grid, details panel.
- `/admin` admin: tree + selected category (master–detail), CRUD and move dialogs.

Out of scope: login, drag-and-drop, image upload, dark mode, i18n.

## 2. Design system mapping

Components come from Element Plus (ADR-0007). `styles/element-theme.css` maps the DESIGN-hp.md tokens to Element Plus CSS variables (`--el-color-primary`, `--el-text-color-*`, `--el-border-radius-*`, `--el-box-shadow*`, `--el-font-family`, `--el-component-size: 44px`) plus a few component rules (uppercase buttons, borderless cards, ink chips). The prototype file `docs/ui-prototypes/assets/element-theme.css` is the starting point. `styles/tokens.css` holds the same tokens for the page chrome that is not an Element Plus component.

| DESIGN-hp.md | Element Plus / element used |
| --- | --- |
| `utility-strip` (ink, 36px) | Plain header: "Shop / Admin" switch; pinned to the top together with the nav bar (T61) |
| `nav-bar-top` (64px, hairline bottom) | Plain header: brand + `el-input` search (storefront) |
| `footer-dark` (ink) | Fixed 28px status bar at the bottom of the window; the page keeps room for it (T60) |
| `button-primary` (blue, 4px, uppercase) | `el-button type="primary"`, one per view: "Show N products", "Add product", "Create / Save" in dialogs |
| `button-outline-ink` | `el-button` default / `plain`: "View details", Rename, Move, Cancel |
| `card-product` (16px radius, Soft Lift) | `el-card shadow="always"`: product cards, tree panel, admin detail panel |
| `category-tab-active` (ink pill) | `el-tag class="chip" closable`: selected-filter chips |
| Floating Modal shadow | `el-drawer` (details, mobile filters), `el-dialog` |
| `primary-soft` | Current node of the admin `el-tree` (`highlight-current`) |
| `bloom-deep` / `error` | `el-button type="danger"`, `el-form` field errors, `ElMessageBox` for a blocked delete |
| Manrope 400/500/600/700 | Substitute for Forma DJR Micro (`--el-font-family`) |

Blue stays scarce, as the design asks: one primary (blue) action per view plus links (the same rule is in `CLAUDE.md`). Chevron decorations are not used: there is no hero band.

## 3. Screens

### Storefront
| Breakpoint | Layout |
| --- | --- |
| ≥ 1024 px | Sticky left tree (300 px) + grid (auto-fill, min 240 px: 3–4 columns). Details open in a right side panel (480 px) over a scrim. |
| 768–1023 px | Same, tree 260 px, 2–3 columns. |
| < 768 px | Tree moves into a full-height "Filters" `el-drawer` (bottom) with "Clear" and "Show N products". Chips scroll horizontally. 2-column compact cards. Details open as a full-screen `el-drawer`. |

Tree behavior: `el-tree show-checkbox` with the total product count per node. Checking a parent checks its whole subtree (Element Plus cascade); a partly checked parent shows the half-checked state. Chips show only the top-most checked categories (a checked parent stands for its subtree), each removable, plus "Clear all". The request sends those chip ids; the server adds descendants (AC-10). Empty state with `el-empty` and "Clear filters". Search box filters by name (server `search` param, debounced 300 ms).

### Admin
| Breakpoint | Layout |
| --- | --- |
| ≥ 768 px | Left `el-tree` panel (340 px, `highlight-current`) with "New category"; right panel with `el-breadcrumb` (path from the top level to the selected category; ancestors are links, the selected category is the last item), name, "Level n of 10" meter, Rename / Move / Delete, subcategory buttons ("Add subcategory" disabled at level 10 with an `el-tooltip`), `el-table` of products (thumb, name, code, price, edit / move / delete). |
| < 768 px | Tree is its own screen; tapping a category drills into the detail screen with "All categories" back button. Table rows become cards. Dialogs open `fullscreen`. |

Dialogs (`el-dialog` + `el-form` with rules):
- Category form: name (required; the server checks uniqueness); parent shown read-only.
- Move category: "Top level" radio plus an `el-tree` whose invalid targets are disabled with the reason ("this category", "inside this category", "would exceed 10 levels", "current parent"); a "Destination" line shows the new path.
- Delete category: `ElMessageBox.alert` with the counts when it is not empty, otherwise `ElMessageBox.confirm`.
- Product form: image preview, name, code auto-filled from the name until edited, category `el-tree-select`, price from / to (`el-input-number`, max ≥ min rule), image URL, description.
- Move product: category `el-tree-select`.
- Delete product: `ElMessageBox.confirm`.

Success shows `ElMessage.success`. A server ProblemDetails `code` maps to the field error (`category.name_taken` → name field) or to an `ElMessage.error`.

## 4. Structure

```
frontend/src/
  main.ts, App.vue, router/index.ts
  api/        http.ts, categories.ts, products.ts, types.ts
  composables/ useCategoryTree.ts, useAsync.ts
  components/ CategoryFilter.vue, ProductCard.vue, ProductDetailDrawer.vue,
              CategoryFormDialog.vue, MoveCategoryDialog.vue, ProductFormDialog.vue, MoveProductDialog.vue
  views/      StorefrontView.vue, AdminView.vue
  styles/     tokens.css, element-theme.css, base.css
```

- `main.ts` imports `element-plus/dist/index.css`, then `styles/tokens.css`, `styles/element-theme.css` and `styles/base.css`. Components and `ElMessage` / `ElMessageBox` are imported on demand by `unplugin-vue-components` / `unplugin-auto-import` with `ElementPlusResolver({ importStyle: false })`: scripts stay on demand, while the library CSS loads once and before the theme. With per-component style imports the library would inject its `:root` variables after the theme and reset them.
- No custom dialog, toast or confirm components: `el-dialog`, `ElMessage` and `ElMessageBox` cover them.

- `useCategoryTree(categories)` exposes `roots`, `byId`, `level`, `height`, `descendants`, `path` and `canMove(id, parentId)`, which returns `null` when the move is allowed or the reason it is not (`self`, `descendant`, `too-deep`, `current-parent`) for the Move dialog. It mirrors the backend `CategoryTree` so the UI can disable invalid targets; the server stays the authority.
- `http.ts` turns a ProblemDetails response into an `ApiError` (`status`, `code`, `detail`, field `errors`); `api/types.ts` mirrors the records in [api.md](../api.md).
- "Live" tree: views reload the tree on mount and on `visibilitychange` when the tab becomes visible.
- `http.ts` uses relative `/api` (proxied by Vite in dev and nginx in Docker), so there is no CORS configuration.

## 5. Accessibility basics (kept small)
- Element Plus controls are real `button`/`input` elements; every field has a label; 44 px touch targets via `--el-component-size`.
- `el-dialog` and `el-drawer` give `role="dialog"`, `aria-modal`, Esc to close and a focus trap; the form focuses its first field on open.
- `el-tree` provides keyboard navigation and `aria-expanded`.

## 6. Testing approach (Vitest + Vue Test Utils, API mocked at the `api/` modules)
- `useCategoryTree.spec.ts`: descendants, level, height, path, `canMove` at the 10-level boundary (AC-4, AC-5) — T40
- `http.spec.ts`: a ProblemDetails response becomes an `ApiError` with `status`, `code` and field `errors` — T40
- `StorefrontView.spec.ts`: checking a parent requests its id and shows its products; clearing the filter shows all (AC-10) — T41
- `ProductDetailDrawer.spec.ts`: renders the category path, price range and description (AC-11) — T41
- `MoveCategoryDialog.spec.ts`: disables the category itself, its descendants and too-deep targets, each with its reason (AC-4, AC-5) — T42
- `ProductFormDialog.spec.ts`: code auto-filled from the name until edited; `priceMax < priceMin` shows an error (AC-7) — T42
- `CategoryFormDialog.spec.ts`: `category.name_taken` from the server shows under the name field (AC-2) — T42

## 7. Risks and open questions
- The exact colors and font come from an HP-inspired system; the brand is fictitious ("Print Catalog") to avoid using HP's identity.
- Placeholder images come from placehold.co; when offline they render as grey frames (acceptable).

## 8. Task breakdown
T40 — Frontend base, T41 — Storefront, T42 — Admin.

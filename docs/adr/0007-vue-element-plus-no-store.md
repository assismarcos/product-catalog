# 0007 — Build the SPA with Vue 3 + Element Plus, themed from the design tokens, with no global store

- Status: Accepted
- Date: 2026-12-06

## Context
The brief prefers Vue and says UI and CSS libraries are welcome. The visual language is fixed by `DESIGN-hp.md` (white canvas, one blue action color, 4px controls, 16px cards, Manrope as font substitute). The screens need a checkbox tree, a tree picker with disabled nodes, dialogs, a side drawer, a table, forms with validation, confirmations and toasts. Writing these by hand, with focus trapping and keyboard support, would eat a large part of the 3–4 hour timebox. The two screens do not share live state: after an admin change, the storefront simply reloads data.

## Decision
- Vue 3.5 with `<script setup>` and TypeScript, Vite, Vue Router (`/` storefront, `/admin` admin). Vitest + Vue Test Utils.
- **Element Plus** (MIT) as the component library: `el-tree` (checkbox filter, admin tree, move picker), `el-tree-select`, `el-dialog`, `el-drawer`, `el-table`, `el-form` rules, `ElMessage`, `ElMessageBox`. Icons from `@element-plus/icons-vue`. Components are registered on demand with `unplugin-vue-components` so only what is used is bundled.
- The look comes from one theme file, `styles/element-theme.css`, that overrides Element Plus CSS variables with the `DESIGN-hp.md` tokens (primary blue, ink text, 4px/16px radius, Soft Lift shadow, Manrope, 44px controls). Page chrome (utility strip, top nav, footer) uses `styles/tokens.css` and scoped styles. Components never hard-code colors.
- State lives in the views and in small composables (`useCategoryTree`, `useAsync`). No Pinia.
- Data access through a ~50-line `fetch` wrapper that turns ProblemDetails into a typed `ApiError`.

## Why Element Plus
- The category tree is the core of the challenge, and `el-tree` covers it natively: checkboxes that cascade to the subtree with a half-checked parent (storefront filter, AC-10), per-node `disabled` (move picker that blocks invalid targets, AC-4, AC-5), custom node slots for product counts, and `highlight-current` for the admin master–detail view.
- `el-tree-select` picks a product's category from the tree without extra code; other kits need a menu and a tree assembled by hand.
- Theming is plain CSS variables (`--el-color-primary`, `--el-border-radius-base`, `--el-component-size`...), so `DESIGN-hp.md` maps to one small file with no Sass build step.
- MIT license, actively maintained, Vue 3 and TypeScript first, and widely used (about 1M npm downloads a week).

## Alternatives considered
- PrimeVue 5 — very complete, but version 5 moved to a proprietary license that needs a license key; 4.5.5 is the last MIT release and is no longer developed.
- Vuetify 4 — the most used Vue kit, but its Material Design look is far from the HP style and would need heavy overrides.
- Naive UI, Quasar — capable, less common in the market; Quasar is a whole framework.
- Headless (Reka UI / shadcn-vue) or plain CSS — full control of the look, but every component must be assembled and styled, which costs time the timebox does not have.
- Pinia — the right tool when several screens share state; here it would be an extra layer with one consumer each.
- Axios — `fetch` is enough for JSON with one error shape.

## Consequences
- Positive: accessible dialogs, drawers and trees out of the box (Esc, focus trap, keyboard navigation); less custom code to write and review; the theme is a single CSS file of variables.
- Negative / accepted trade-offs: a larger bundle than hand-written components (reduced by on-demand import); a few Element Plus details (default spacing, transitions) differ slightly from `DESIGN-hp.md` and are accepted.

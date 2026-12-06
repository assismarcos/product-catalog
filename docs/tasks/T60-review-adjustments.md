# T60 — Review adjustments

- Phase: after delivery (requested by the developer after reviewing the running app)
- Estimate: 20 min
- Depends on: T52
- Runs in parallel with: —
- Agent: main session
- Design: DD-03 §2–§3, DD-04 §3

## Goal
Apply the changes the developer asked for after using the delivered app.

## Changes
1. **Admin path (bug):** the breadcrumb above the category details listed only the ancestors. Element Plus styles the last breadcrumb item as plain text, so the parent looked like the selected category and could not be clicked. The path now ends with the selected category, and every ancestor is a link.
2. **Status bar:** the page footer becomes a fixed, 28 px status bar at the bottom of the window.
3. **Seed:** 8 more products (19 instead of 11, +73%), two per leaf category, with the same placeholder image pattern. Real product images were considered and declined by the developer to save effort.
4. **README:** commands to remove the images Compose built, to start from scratch.

## Scope — files you may create or change
- `frontend/src/views/AdminView.vue`, `frontend/src/views/__tests__/AdminView.spec.ts` (new)
- `frontend/src/App.vue`, `frontend/src/styles/tokens.css` (`--status-height`)
- `backend/src/ProductCatalog.Infrastructure/Persistence/Seed/catalog-seed.json`
- Seed counts in `backend/tests/ProductCatalog.IntegrationTests/` (`CatalogSeederTests`, `HostTests`, `CategoriesApiTests`, `ProductsApiTests`)
- Docs that state the seed counts, the admin path or the footer: `README.md`, `DECISIONS.md`, `docs/api.md`, `docs/design/DD-02`, `DD-03`, `DD-04`, `docs/tasks/T30`, `docs/tasks/README.md`, this file

## Tests to write first (red)
- `AdminView.spec.ts`: `breadcrumb_WithSubcategorySelected_EndsWithItAndLinksEveryAncestor`
- Seed counts in the integration tests updated to 19 products (Business 10, Publishing & Custom 9, Business + Specialty & Custom 14) before the JSON changes

## Definition of done
- [ ] Tests above seen failing, then passing; all gates green
- [ ] Only files inside Scope changed
- [ ] One commit `[T60] <summary>`; merge into `main`, push the branch and `main`
- [ ] Short report: files changed, tests added, decisions taken

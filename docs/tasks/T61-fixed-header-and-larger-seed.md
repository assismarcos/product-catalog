# T61 — Fixed header and larger seed

- Phase: after delivery (requested by the developer)
- Estimate: 30 min
- Depends on: T60
- Runs in parallel with: —
- Agent: main session
- Design: DD-03 §2, DD-04 §3

## Goal
Pin the top bars like the status bar, make the seed big enough for a demo, and give the demo a branch that reaches the depth limit.

## Changes
1. **Fixed header:** the utility strip stays pinned to the top (same height), with the nav bar right below it. Sticky panels in the storefront and the admin start below both bars and stop above the status bar (`--header-height`).
2. **Depth demo branch:** a top-level "Tree Depth Demo" category with subcategories down to "Tree Depth Level 10" (the maximum), two products per level whose description names their category and level. Its name sorts after "Print Products", so the brief's catalog stays first in the tree and is still the admin's first selection.
3. **Larger seed:** 20 products per leaf category of the brief's catalog. With the demo branch: 17 categories and 100 products. The seed file becomes a list of top-level categories, and `CatalogSeeder` adds each one.
4. **Cleanup:** unused declarations removed from the backend (checked with IDE0005, IDE0051, IDE0052, IDE0059, IDE0060, IDE0035 and CA1823 raised to warnings for one build).

## Scope — files you may create or change
- `frontend/src/App.vue`, `frontend/src/styles/tokens.css`, `frontend/src/views/AdminView.vue`, `frontend/src/views/StorefrontView.vue` (sticky offsets only)
- `backend/src/ProductCatalog.Infrastructure/Persistence/Seed/catalog-seed.json`, `CatalogSeeder.cs`
- Seed counts in `backend/tests/ProductCatalog.IntegrationTests/` (`CatalogSeederTests`, `HostTests`, `CategoriesApiTests`, `ProductsApiTests`); any backend file with an unused declaration
- Docs that state the seed or the header: `README.md`, `DECISIONS.md`, `docs/api.md`, `docs/design/DD-02`, `DD-03`, `DD-04`, `docs/tasks/T30`, `docs/tasks/README.md`, this file

## Tests to write first (red)
- Seed counts updated before the JSON changes: 17 categories, 100 products; Print Products 80 (Business 40, Publishing & Custom 40); Business + Specialty & Custom 60; "Tree Depth Level 10" at level 10 with 2 products

## Definition of done
- [ ] Tests above seen failing, then passing; all gates green
- [ ] Only files inside Scope changed
- [ ] Commit only when the developer asks (more changes may join this branch): `[T61] <summary>`; merge into `main`, push the branch and `main`
- [ ] Short report: files changed, tests changed, decisions taken

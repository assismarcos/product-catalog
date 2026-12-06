# Gaps, improvements and production readiness

The brief is open on purpose. This file lists (1) what it leaves open and how we resolve it, (2) small additions worth their cost inside the timebox, (3) what we deliberately leave for later, and (4) what it takes to go to production, which the brief asks to discuss in the follow-up.

## 1. Gaps in the brief and our reading

| # | Open point | Our decision | Where |
| --- | --- | --- | --- |
| G1 | Is the name unique globally or among siblings? | **Globally**, ignoring case and surrounding spaces ("every category name must be unique"). | AC-2, DD-01 |
| G2 | How is depth counted? Is "Print Products" a category? | Top level = level 1. "Print Products" is a normal top-level category; more top-level categories are allowed. | AC-5 |
| G3 | Depth on **move**, not only on create. | Check the whole moved subtree: `level(newParent) + height(node) ≤ 10`. | AC-5, ADR-0004 |
| G4 | Cycles are not mentioned. | Moving a category under itself or a descendant is rejected. | AC-4 |
| G5 | What happens to children and products on delete? | Delete is blocked until the category is empty; no cascade. | AC-6 |
| G6 | One category per product, or many? | One ("move products between categories" implies a single home). | AC-7 |
| G7 | Can products sit in non-leaf categories? | Yes; the sample only has them in leaves, nothing forbids it. | DD-02 |
| G8 | Multi-category filter: AND or OR? Include subcategories? | OR (union), and selecting a category includes its descendants. With one category per product, AND would almost always be empty. | AC-10 |
| G9 | "Live" category tree. | Read from the database on every load and when the tab regains focus. No push (SignalR is a future item). | AC-9 |
| G10 | `priceRange` is free text. | Stored as `PriceMin`/`PriceMax` decimals (USD); text is a display format. Seed parses "$15 - $100". | DD-02 |
| G11 | The JSON `id` is a slug, categories have no id. | Integer ids for both; product `id` becomes a unique `Slug` ("product code"). | Data model |
| G12 | Admin vs customer access is not specified. | No authentication in this version; the admin UI is a separate route (`/admin`) and the admin operations are the write actions (POST/PUT/DELETE) of the two controllers, so a policy can be added to them later. Stated loudly in DECISIONS.md. | ADR-0009 |
| G13 | Sibling order. | Alphabetical. No manual ordering. | AC-9 |

## 2. Small additions included (cheap, clear value)

- **Product counts in the tree** (own and with descendants) — helps customers and Bob see where things are. One grouped query.
- **Name search on the storefront** — one `LIKE` parameter; first item to cut if time runs out.
- **Move dialog that disables invalid targets** with the reason (itself, inside itself, would exceed 10 levels) — turns server errors into guidance.
- **Depth meter "Level n of 10"** in the admin and "Add subcategory" disabled at level 10.
- **Blocked delete with counts** ("still has 2 subcategories and 3 products").
- **Breadcrumb (category path)** in the product details.
- **Health check endpoint** and Docker health checks so `compose up` starts in the right order.

## 3. Future improvements (deliberately cut)

Ordered by value for Bob and customers.

1. **Authentication and roles** for the admin (Entra ID / OIDC, or ASP.NET Core Identity with a seeded admin).
2. **Drag-and-drop** to move categories and products in the admin tree (the Move dialog stays as the accessible fallback).
3. **Manual sibling ordering** (`SortOrder` column + up/down or drag).
4. **Image upload** to blob storage instead of URLs; responsive image sizes.
5. **Pagination and sorting** (price, name) for the product list; price range filter (already possible with decimals).
6. **Bulk actions**: move or delete several products at once.
7. **Soft delete / archive and audit history** (who changed what, undo for accidental moves).
8. **Product publishing state** (draft / published) and **per-quantity pricing** (price tiers, finishes, paper stock) — real print-shop needs.
9. **Full-text search** across name and description.
10. **Real-time tree updates** (SignalR) when several admins work at the same time.
11. **Import/export** of the catalog in the JSON format Bob already uses.
12. **End-to-end tests** (Playwright) for the main flows; **architecture tests** (NetArchTest) for the layering rule.
13. **i18n and currency formatting**; dark mode (Element Plus supports it through its CSS variables).

## 4. Production readiness

What must change before real users touch it, grouped by risk.

### Security
- Authentication and an `Admin` policy on all write endpoints (`[Authorize(Policy = "Admin")]` on the write actions); login in the SPA.
- Secrets from a secret store (Key Vault / AWS Secrets Manager), never `.env`; a least-privilege SQL login instead of `sa`.
- HTTPS everywhere, HSTS, security headers (CSP, X-Content-Type-Options), CORS locked to the real origin if the SPA is ever served from another host.
- Validate image URLs (allow-list hosts) or move to uploads, to avoid hot-linking arbitrary content.
- Rate limiting on write endpoints.

### Data integrity
- Serialize tree writes (`SERIALIZABLE` transaction or `sp_getapplock`) so concurrent moves cannot create a cycle or exceed 10 levels (ADR-0004).
- Optimistic concurrency (`rowversion`) on categories and products so two admins do not overwrite each other silently.
- Run migrations as a separate step in the pipeline (migration bundle or idempotent script), not at app startup; seed only in non-production.
- Automated backups and a tested restore; point-in-time recovery on managed SQL (Azure SQL / RDS).

### Operations
- CI/CD: build, unit + integration tests (Testcontainers runs in CI), lint and image build already run in GitHub Actions (T62); still missing: vulnerability scan, image publishing and deploy to staging then production.
- Structured logging with correlation ids, metrics and traces through OpenTelemetry to a backend (Application Insights, Grafana, Datadog).
- Readiness vs. liveness health checks; alerts on error rate and latency.
- Managed hosting: container app / App Service / ECS for the API, static hosting + CDN for the SPA, managed SQL Server.
- Environment configuration per stage; feature flags if needed.

### Performance (only when the catalog grows)
- Cache the category tree (memory or Redis) and invalidate on category writes; ETag on `GET /api/categories/tree`.
- Pagination on products; recursive CTE or closure table if categories reach thousands (ADR-0004).
- CDN and resized images.

### Quality
- Accessibility audit (WCAG 2.2 AA) and cross-browser checks on real devices.
- Error tracking in the SPA (Sentry or similar).
- Load test of the storefront read endpoints.

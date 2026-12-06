# Decisions

What I assumed, what I traded off, what I cut, how I used AI tools, and what it takes to go further. Each point links to the full record: architecture decisions in [docs/adr](docs/adr), gaps and future work in [docs/improvements.md](docs/improvements.md).

> **The admin is open.** There is no authentication in this version (ADR-0009). Do not deploy it like this.

## Assumptions

The brief leaves some rules open on purpose. How I read them ([improvements.md §1](docs/improvements.md#1-gaps-in-the-brief-and-our-reading)):

- **Category names are unique across the whole catalog**, ignoring case and surrounding spaces, not only among siblings.
- **Depth:** a top-level category is level 1 and the maximum is level 10. "Print Products" is an ordinary top-level category, and more can be added.
- **Moves are checked too:** a category cannot move under itself or a descendant, and the whole moved subtree must stay within 10 levels (`level(newParent) + height(subtree) ≤ 10`).
- **Delete is blocked until a category is empty** (no subcategories, no products). Nothing cascades; the message says what is left.
- **A product belongs to exactly one category**, which may be any category, not only a leaf.
- **The multi-category filter is a union (OR) and includes subcategories.** With one category per product, AND would almost always be empty.
- **"Live" tree:** read from the database on every load and when the tab regains focus; no push.
- **Price range** is stored as two decimals (USD) and shown as text; the seed parses `"$15 - $100"`. The JSON `id` becomes the product's unique code (slug); records get integer ids.
- Siblings are sorted by name; there is no manual ordering.
- **Seed:** the brief's catalog grown to 80 products (20 per leaf category) so filtering and the product table have more to show, plus a "Tree Depth Demo" branch that reaches level 10 with two products per level, for demonstrating the depth limit (100 products in total). New products use the same placeholder images.

## Trade-offs

| Decision | Why | Cost | Record |
| --- | --- | --- | --- |
| Four projects (Domain, Application, Infrastructure, Api), two test projects | Rules testable without a database; layers easy to explain | More projects than a single web app | [ADR-0002](docs/adr/0002-four-layer-solution.md) |
| SQL Server 2022 + EF Core 10 code-first; migrate and seed at startup in Development | One-command demo; constraints (unique indexes, FKs without cascade, CHECKs) are the real guard | Startup migration is not for production | [ADR-0003](docs/adr/0003-sql-server-ef-core.md) |
| Category tree as an adjacency list, validated in memory by `CategoryTree` | A catalog has dozens of categories: one query, simple and fully unit-tested rules | Concurrent moves are not serialized (production item) | [ADR-0004](docs/adr/0004-adjacency-list-category-tree.md) |
| `Result<T>` with typed errors, mapped to ProblemDetails with a stable `code` | The UI shows the right message next to the right field; no exceptions for expected failures | A little more code in services | [ADR-0005](docs/adr/0005-result-pattern-problem-details.md) |
| Thin controllers calling explicit services; no MediatR, AutoMapper, FluentValidation, generic repository | Twelve endpoints read top to bottom; nothing to learn first | Manual DTO mapping | [ADR-0006](docs/adr/0006-controllers-and-explicit-services.md) |
| Vue 3 + Element Plus themed from the design tokens; no global store | Tree, tree-select, dialogs and forms come ready and accessible; state stays in views and two composables | The look is bounded by what the theme variables allow | [ADR-0007](docs/adr/0007-vue-element-plus-no-store.md) |
| Unit tests for rules; integration tests against real SQL Server (Testcontainers + Respawn) | Collation, unique indexes and restricted deletes are tested where they live | Integration tests need Docker | [ADR-0008](docs/adr/0008-testing-strategy.md) |
| No authentication; admin writes and storefront reads kept apart | Fits the timebox; a policy can be added to the write actions later | The admin is open | [ADR-0009](docs/adr/0009-no-authentication-in-scope.md) |

The server is the authority for every rule. The admin UI mirrors the tree rules only to guide Bob: the Move dialog disables invalid targets and says why.

Small additions that were cheap and worth it: product counts in the tree, storefront name search, the Move dialog with reasons, a "Level n of 10" depth meter, blocked delete with counts, the category path on product details, and health checks so Compose starts services in order ([improvements.md §2](docs/improvements.md#2-small-additions-included-cheap-clear-value)).

## What was cut

Left out on purpose, in order of value ([improvements.md §3](docs/improvements.md#3-future-improvements-deliberately-cut)): authentication and roles, drag-and-drop moves, manual sibling ordering, image upload, pagination and sorting, bulk actions, soft delete and audit history, draft/published state and price tiers, full-text search, real-time updates, import/export, end-to-end and architecture tests, i18n and dark mode.

## How AI tools were used

Built with Claude Code in a spec-driven workflow ([ADR-0010](docs/adr/0010-spec-driven-ai-assisted-workflow.md), [docs/genai](docs/genai)):

1. **Spec, designs and ADRs first.** AI drafted them from the brief; I reviewed, corrected and approved them before any code ([planning prompt](docs/genai/01-planning-prompt.md)).
2. **One task file per unit of work** (`docs/tasks`), with its scope, the tests to write first and a definition of done. The working rules for the AI (layering, tests, comments, git flow) are in `CLAUDE.md`.
3. **Test first** for the domain and services: failing tests, then code, then refactor. Integration and UI tests were each seen failing once.
4. **Two tasks at most in parallel**, each in its own branch; every diff reviewed before merging, with all gates green.
5. **Mistakes the AI made and that review or tests caught** are logged in [03-review-log.md](docs/genai/03-review-log.md), for example validation errors keyed by C# names instead of JSON names, and a LINQ query EF Core could not translate.

Where AI is trusted less (tree rules, error mapping, test fixtures), review was line by line and the tests sit on the 9/10/11 boundaries ([workflow](docs/genai/02-workflow.md)).

## Known limitations

Found in the final review and left as they are, because each one is small and none breaks an acceptance criterion:

- **OpenAPI response schemas:** the actions return `IActionResult`, so the Scalar reference lists the routes and request bodies but not the response shapes. Adding `[ProducesResponseType<T>]` to each action would fix it; [docs/api.md](docs/api.md) is the contract meanwhile.
- **Filter chips:** the close icon of Element Plus `el-tag` cannot be reached with the keyboard. Keyboard users uncheck the category in the tree instead.
- **Admin background:** the admin page uses the white page background, not the light grey of the prototype.
- **Product cards** show no description, because the list endpoint returns summaries; the description is in the details panel.
- **Responsive admin:** the storefront was checked in a browser at 360, 768 and 1280 px; the admin layout was built and unit-tested for those breakpoints but not checked in a browser.
- **Frontend test speed:** Vitest transforms Element Plus so that form rules run in tests, which takes the suite from about 6 s to about 20 s.
- **npm audit** reports moderate advisories in development-only packages (build and test tooling); none ship in the built SPA.

## Next steps

1. Authentication with an `Admin` policy on the write actions, and login in the SPA.
2. Optimistic concurrency (`rowversion`) and serialized tree writes.
3. Drag-and-drop in the admin tree, with the Move dialog kept as the accessible fallback.
4. Pagination and sorting on the product list.
5. End-to-end tests (Playwright) for the main flows, added to the CI workflow (which already runs every other gate), and a deployment pipeline.

## Production readiness

Summary of [improvements.md §4](docs/improvements.md#4-production-readiness):

- **Security:** authentication and an admin policy; secrets from a secret store and a least-privilege SQL login instead of `sa`; HTTPS, HSTS and security headers; image URL allow-list or uploads; rate limiting on writes.
- **Data integrity:** serialized tree writes, optimistic concurrency, migrations as a pipeline step (not at startup), seed only outside production, tested backups.
- **Operations:** CI/CD with tests and image scanning, structured logs and OpenTelemetry, readiness and liveness checks with alerts, managed hosting for API, SPA and SQL.
- **Performance, when the catalog grows:** cache the tree with an ETag, paginate products, consider a closure table for thousands of categories.
- **Quality:** accessibility audit (WCAG 2.2 AA), SPA error tracking, load tests of the read endpoints.

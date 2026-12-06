# Product Catalog

[![CI](https://github.com/assismarcos/product-catalog/actions/workflows/ci.yml/badge.svg)](https://github.com/assismarcos/product-catalog/actions/workflows/ci.yml)

A catalog manager for a commercial printing company. Bob, the catalog manager, organizes a category tree (up to 10 levels deep) and the products inside it; customers browse the tree, filter products by one or more categories and open a product's details on any device.

- **Backend**: ASP.NET Core (.NET 10) Web API in four layered projects, EF Core 10 and SQL Server 2022.
- **Frontend**: Vue 3 + TypeScript + Vite, with Element Plus themed from the design tokens.
- **Process**: spec first, then design docs, ADRs and small task files, built test-first with Claude Code as the AI assistant.
- **Run**: one Docker Compose command starts the database, the API and the web app, with a seeded catalog.

| Storefront, desktop (1280 px) | Storefront, phone (360 px) |
| --- | --- |
| <img src="docs/screenshots/storefront-desktop.png" alt="Storefront with the category tree and product grid" width="560"> | <img src="docs/screenshots/storefront-mobile.png" alt="Storefront on a phone with the Filters button" width="220"> |

## Run it from scratch

You only need **Git** and **Docker** with Compose v2 (Docker Desktop on Windows and macOS), and Docker must be running. SQL Server needs about 2 GB of memory. The .NET SDK and Node.js are only needed to run without Docker.

```bash
git clone https://github.com/assismarcos/product-catalog.git
cd product-catalog
cp .env.example .env            # PowerShell: Copy-Item .env.example .env
docker compose up --build
```

The first run downloads the base images (the SQL Server image alone is about 2 GB) and builds the API and web images, which takes a few minutes. On startup the API creates the database and loads the demo catalog.

| What | URL |
| --- | --- |
| Storefront | http://localhost:8080 |
| Admin | http://localhost:8080/admin |
| API reference (Scalar) | http://localhost:5080/scalar |
| Health check | http://localhost:5080/health |

There is no login: the admin is open in this version ([ADR-0009](docs/adr/0009-no-authentication-in-scope.md)). The password in `.env.example` is for local demos only.

### Demo data

The seed runs when the database is empty and creates 17 categories and 100 products:

| Branch | Content |
| --- | --- |
| Print Products | The catalog from the challenge's sample JSON: Business (Business Essentials, Marketing Materials) and Publishing & Custom (Publishing & Stationery, Specialty & Custom), with 20 products in each of the four leaf categories |
| Tree Depth Demo | A chain of categories from level 1 down to "Tree Depth Level 10", the maximum depth, with two products per level whose description names their category and level |

Products use placeholder images. Prices are stored as a minimum and a maximum in USD and shown as a range.

### Stop and reset

| Command | Effect |
| --- | --- |
| `Ctrl+C` | Stops the containers; data is kept |
| `docker compose down` | Removes the containers; data is kept |
| `docker compose down -v` | Also deletes the database. The next start seeds the demo catalog again |
| `docker compose down -v --rmi local` | Also removes the API and web images, to start completely from scratch |
| `docker compose down -v --rmi all` | Same, plus the SQL Server image (downloaded again on the next start) |
| `docker builder prune` | Optional: removes the build cache left by the image builds |

### Troubleshooting

| Symptom | Fix |
| --- | --- |
| `required variable MSSQL_SA_PASSWORD is missing a value: Copy .env.example to .env` | Run the `cp .env.example .env` step |
| Port already allocated | Free ports 8080, 5080 and 1433. A local SQL Server often holds 1433 |
| The `db` container stays unhealthy or restarts | Give Docker at least 2 GB of memory (Docker Desktop settings) |
| The catalog does not show seed changes | The seed only runs on an empty database: `docker compose down -v`, then start again |
| Cannot connect to the Docker daemon | Start Docker Desktop |

## Two-minute tour

1. Open the **storefront**. Check "Business" in the tree: the grid shows the products of its subcategories. Check "Specialty & Custom" too: the results are the union of both. Type in the search box to narrow by name.
2. Click a product. Its details open in a side panel with the category path; on a phone they fill the screen.
3. Open the **admin** and select "Tree Depth Level 10". The depth meter reads "Level 10 of 10" and "Add subcategory" is disabled.
4. Select "Business" and click **Move**. "Tree Depth Level 9" is disabled with the reason "would exceed 10 levels", and the category's own descendants are disabled as "inside this category".
5. Click **New category** and type "business". The server rejects the duplicate name (409) and the error appears under the name field.
6. Delete "Business Essentials". The delete is blocked and the message says how many products it still has.
7. Add a product with a maximum price lower than the minimum: the form shows the error before anything is sent.
8. In Scalar, call `PUT /api/categories/{id}/parent` to move "Print Products" (id 1) under "Business" (id 2): the API answers 400 with the code `category.cycle`.

## How the challenge requirements are met

| Requirement | Where |
| --- | --- |
| Category tree up to 10 levels, with unique names | `CategoryTree` in the Domain checks cycles and depth (`MaxDepth = 10`); a unique index under a case-insensitive collation guards names ([DD-01](docs/design/DD-01-category-management.md), [ADR-0004](docs/adr/0004-adjacency-list-category-tree.md)) |
| Create, rename, move and delete categories | `CategoriesController` and `CategoryService`; delete is blocked while a category has subcategories or products |
| Create, edit, delete and move products | `ProductsController` and `ProductService` ([DD-02](docs/design/DD-02-products-and-storefront.md)) |
| Storefront with the live tree, multi-category filter and product details | `StorefrontView`: the tree is read from the API on load and when the tab regains focus; the filter includes descendants ([DD-03](docs/design/DD-03-frontend.md)) |
| Works on phones and desktops | Element Plus layouts with breakpoints at 768 and 1024 px; the filter becomes a drawer and details a full-screen sheet on phones |
| Seed from the sample JSON | `CatalogSeeder` reads an embedded JSON file on first start ([DD-04](docs/design/DD-04-runtime-and-quality.md)) |
| README with setup instructions | This file |
| Assumptions, trade-offs, cuts and AI usage | [DECISIONS.md](DECISIONS.md) |

## User stories

> **US-1 (Admin)**: **As** Bob, the catalog manager, **I want to** create, rename, move and delete categories, **so that** I can reorganize the catalog whenever print lines or promotions change.

> **US-2 (Admin)**: **As** Bob, **I want to** create, edit, delete and move products between categories, **so that** the catalog always shows what we sell.

> **US-3 (Storefront)**: **As** a customer, **I want to** browse the live category tree, filter products by one or more categories and open a product's full details, **so that** I can find the print product I need on any device.

The acceptance criteria are AC-1 to AC-13 in [docs/spec/user-stories.md](docs/spec/user-stories.md). Key rules:
- Category names are unique across the whole catalog, ignoring case and surrounding spaces.
- A top-level category is level 1; no category may sit deeper than level 10, on create or on move.
- A category cannot move under itself or one of its descendants.
- A category is deleted only when it has no subcategories and no products; nothing cascades.
- Selecting categories shows the products of every selected category and their descendants.

## Tech stack

| Area | Choice |
| --- | --- |
| Backend | .NET 10, ASP.NET Core controllers, EF Core 10 with SQL Server, DataAnnotations validation, Scalar for the API reference |
| Database | SQL Server 2022 (Developer edition in a container) |
| Frontend | Vue 3.5 with `<script setup>` and TypeScript, Vite, Vue Router, Element Plus |
| Tests | xUnit v3, Shouldly, NSubstitute, Testcontainers, Respawn, Vitest, Vue Test Utils |
| Runtime and CI | Docker Compose, nginx, GitHub Actions |

## Architecture

Four .NET projects. Dependencies point inward ([architecture.md](docs/architecture.md)).

| Project | Responsibility |
| --- | --- |
| `ProductCatalog.Domain` | Entities, the category tree rules and invariants. No dependencies |
| `ProductCatalog.Application` | Services (`CategoryService`, `ProductService`), DTOs, `Result` and errors, repository ports. Depends on Domain only |
| `ProductCatalog.Infrastructure` | EF Core `DbContext`, configurations, migrations, repositories, seed |
| `ProductCatalog.Api` | Controllers, error mapping to ProblemDetails, health check, OpenAPI, `Program.cs` |

The Vue app keeps one concern per folder:
- `api`: the `fetch` wrapper that turns ProblemDetails into a typed error, and one function per endpoint.
- `composables`: `useCategoryTree` (mirrors the tree rules to guide the user) and `useAsync`.
- `components`: dialogs, the category filter, product cards and the details drawer.
- `views`: the storefront (`/`) and the admin (`/admin`).
- `styles`: design tokens and the Element Plus theme.

### Key decisions

Each decision has an ADR in [docs/adr/](docs/adr); [DECISIONS.md](DECISIONS.md) summarizes them with their costs.

| Decision | Why | ADR |
| --- | --- | --- |
| Four projects, dependencies pointing inward | Rules are testable without a database or the web | [0002](docs/adr/0002-four-layer-solution.md) |
| SQL Server with EF Core code-first migrations | Unique indexes, foreign keys without cascade and CHECK constraints are the real guard | [0003](docs/adr/0003-sql-server-ef-core.md) |
| Tree as an adjacency list, validated in memory | A catalog has dozens of categories: one query and fully unit-tested rules | [0004](docs/adr/0004-adjacency-list-category-tree.md) |
| `Result<T>` for expected failures, mapped to ProblemDetails with a stable `code` | The UI shows the right message next to the right field | [0005](docs/adr/0005-result-pattern-problem-details.md) |
| Thin controllers and explicit services; no MediatR, AutoMapper or FluentValidation | Twelve endpoints that read top to bottom | [0006](docs/adr/0006-controllers-and-explicit-services.md) |
| Vue 3 + Element Plus, no global store | Tree, tree-select, dialogs and forms come ready; state stays in views and composables | [0007](docs/adr/0007-vue-element-plus-no-store.md) |
| Integration tests on a real SQL Server (Testcontainers) | Collation, unique indexes and restricted deletes are tested where they live | [0008](docs/adr/0008-testing-strategy.md) |
| No authentication in this version | Fits the timebox; the write actions are kept apart so a policy can be added later | [0009](docs/adr/0009-no-authentication-in-scope.md) |

## API

| Method | Path | Purpose |
| --- | --- | --- |
| GET | `/api/categories/tree` | Category tree with product counts (own and with descendants) |
| GET | `/api/categories/{id}` | One category |
| POST | `/api/categories` | Create, at the top level or under a parent |
| PUT | `/api/categories/{id}` | Rename |
| PUT | `/api/categories/{id}/parent` | Move (no cycles, at most 10 levels) |
| DELETE | `/api/categories/{id}` | Delete, only when empty |
| GET | `/api/products?categoryIds=2&categoryIds=7&search=card` | Products of the selected categories and their descendants |
| GET | `/api/products/{id}` | Product details with the category path |
| POST | `/api/products` | Create |
| PUT | `/api/products/{id}` | Update |
| PUT | `/api/products/{id}/category` | Move to another category |
| DELETE | `/api/products/{id}` | Delete |

Errors use ProblemDetails with a stable `code` (for example `category.max_depth_exceeded`) and field errors on 400. The full contract, error codes and examples are in [docs/api.md](docs/api.md).

## Tests

118 backend tests and 44 frontend specs. CI runs all of them on every push and pull request ([.github/workflows/ci.yml](.github/workflows/ci.yml)), together with the format check, lint and a build of both Docker images.

| Project | Covers |
| --- | --- |
| `ProductCatalog.UnitTests` (75) | Domain: the tree rules at the 9/10/11 boundaries and entity invariants. Application: `Result` and both services' error codes |
| `ProductCatalog.IntegrationTests` (43) | Against a real SQL Server: persistence (unique indexes, restricted deletes, the filter query, the seed) and every endpoint over HTTP. Also 12 pure tests of helpers (price parser, error mapping) that need no Docker |
| Frontend (Vitest, 44) | The API client, `useCategoryTree`, the storefront filter, the details drawer, the admin dialogs and the admin path |

```bash
# Backend unit tests (no Docker needed)
dotnet test backend/ProductCatalog.slnx --filter "Category!=Integration"

# All backend tests (Docker must be running: Testcontainers starts SQL Server)
dotnet test backend/ProductCatalog.slnx

# Frontend
cd frontend && npm ci && npm run test
```

Other checks:
- `dotnet format backend/ProductCatalog.slnx --verify-no-changes`
- `npm run lint`
- `npm run build`

The build treats warnings as errors. Integration tests use their own container and never touch the Compose database.

## Running without Docker

Prerequisites: .NET 10 SDK or later, Node.js 22 (22.12 or later) and npm. Docker is still used for the database.

```bash
cp .env.example .env
docker compose up -d db                               # 1. SQL Server only, on localhost:1433
dotnet run --project backend/src/ProductCatalog.Api   # 2. API on http://localhost:5080
cd frontend && npm ci && npm run dev                  # 3. App on http://localhost:5173
```

`npm run dev` proxies `/api` to `http://localhost:5080`. `dotnet run` uses the `http` profile in `backend/src/ProductCatalog.Api/Properties/launchSettings.json`, which sets:
- the Development environment, which migrates and seeds at startup;
- port 5080;
- the connection string in `appsettings.Development.json`, with the same demo password as `.env.example`.

`dotnet tool restore` installs the local `dotnet-ef`, needed only to add migrations.

## Repository layout

```text
backend/     ProductCatalog.slnx, src/ (Domain, Application, Infrastructure, Api), tests/ (UnitTests, IntegrationTests), Dockerfile
frontend/    Vue app: src/api, composables, components, views, styles; Dockerfile and nginx.conf
docs/        spec, design docs (DD-01..04), ADRs, task files, api.md, architecture.md, genai/, UI prototypes, screenshots
.github/     CI workflow
```

## Documentation

Read in this order:

1. [docs/spec/user-stories.md](docs/spec/user-stories.md): what is built and the acceptance criteria (AC-1 to AC-13).
2. [docs/architecture.md](docs/architecture.md): layers, data model, frontend structure, tests and runtime.
3. [docs/api.md](docs/api.md): endpoints, shapes and error codes.
4. [docs/design/](docs/design): how each feature is built (DD-01 categories, DD-02 products and storefront, DD-03 frontend, DD-04 runtime and quality).
5. [docs/adr/](docs/adr): decisions with their alternatives (ADR-0001 to ADR-0010).
6. [docs/tasks/](docs/tasks): units of work with scope, tests first and estimates.
7. [docs/improvements.md](docs/improvements.md): gaps in the challenge, small additions, future work and production readiness.
8. [docs/genai/](docs/genai): how AI tools were used.
9. [docs/ui-prototypes/](docs/ui-prototypes): interactive UI prototypes for both pages at desktop and phone widths (open `index.html`; static HTML, no build needed).
10. [docs/DESIGN-hp.md](docs/DESIGN-hp.md): design tokens and component rules for the UI.

## AI-assisted development

The project was built with Claude Code using a spec-driven workflow:
1. User stories with acceptance criteria.
2. Design docs and ADRs.
3. One task file per unit of work, with its scope, the tests to write first and a definition of done.
4. Each task implemented test-first on its own branch, at most two in parallel, and reviewed before it was merged.
5. Every gate green before a merge: build without warnings, unit and integration tests, format, lint.

The working rules for the AI (layering, tests, comments, git flow) are in [CLAUDE.md](CLAUDE.md). The GenAI notes are in [docs/genai/](docs/genai):

| File | Content |
| --- | --- |
| [01-planning-prompt.md](docs/genai/01-planning-prompt.md) | The prompt that produced the plan, and what was checked in its output |
| [02-workflow.md](docs/genai/02-workflow.md) | The workflow, where AI is trusted more or less, and the guard rails |
| [03-review-log.md](docs/genai/03-review-log.md) | Mistakes in AI-generated work caught by tests and review, and their fixes |

## Requirements traceability

| Criterion | Summary | Design | Tasks |
| --- | --- | --- | --- |
| AC-1 | Create a category at the top level or under another | DD-01 | T10, T11, T20, T30, T42 |
| AC-2 | Names unique across the catalog, ignoring case (409) | DD-01 | T11, T20, T30, T42 |
| AC-3 | Rename; the uniqueness rule applies | DD-01 | T10, T20, T42 |
| AC-4 | Move with the subtree; no cycles (400) | DD-01 | T10, T20, T30, T42 |
| AC-5 | Never deeper than level 10, on create or move (422) | DD-01 | T10, T20, T30, T42 |
| AC-6 | Delete only when empty (409), nothing removed otherwise | DD-01 | T11, T20, T30, T42 |
| AC-7 | Create, edit and delete products | DD-02 | T10, T21, T30, T42 |
| AC-8 | Move a product to another category | DD-02 | T21, T30, T42 |
| AC-9 | Live category tree from the database | DD-02, DD-03 | T20, T30, T41 |
| AC-10 | Multi-category filter including descendants | DD-02, DD-03 | T21, T30, T41 |
| AC-11 | Product details: side panel on desktop, full screen on phones | DD-02, DD-03 | T21, T30, T41 |
| AC-12 | Usable from 360 px phones to desktops | DD-03 | T40, T41, T42 |
| AC-13 | Seeded on first start | DD-04 | T11, T30, T50, T61 |

## Future improvements

Ordered by value; the full list with production readiness is in [docs/improvements.md](docs/improvements.md) and [DECISIONS.md](DECISIONS.md).
- Authentication with an admin policy on the write endpoints.
- Optimistic concurrency and serialized tree writes, so two admins cannot break the rules together.
- Drag-and-drop moves in the admin tree, with the Move dialog kept as the accessible fallback.
- Pagination and sorting on the product list; image upload instead of URLs.
- End-to-end tests (Playwright) and a deployment pipeline.

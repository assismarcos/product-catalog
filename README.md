# Product Catalog

[![CI](https://github.com/assismarcos/product-catalog/actions/workflows/ci.yml/badge.svg)](https://github.com/assismarcos/product-catalog/actions/workflows/ci.yml)

A catalog manager for a commercial printing company. Bob, the catalog admin, manages a category tree (up to 10 levels) and the products in it; customers browse the tree and filter products by one or more categories.

- **Backend:** ASP.NET Core 10 (controllers), EF Core 10, SQL Server 2022
- **Frontend:** Vue 3 + TypeScript + Vite, Element Plus themed from the design tokens
- **Tests:** xUnit v3 (unit), Testcontainers SQL Server (integration), Vitest (frontend)

Why it is built this way: [DECISIONS.md](DECISIONS.md). All specs, designs and decision records: [docs/](docs/README.md).

## Screenshots

| Storefront, desktop (1280 px) | Storefront, phone (360 px) |
| --- | --- |
| <img src="docs/screenshots/storefront-desktop.png" alt="Storefront with the category tree and product grid" width="560"> | <img src="docs/screenshots/storefront-mobile.png" alt="Storefront on a phone with the Filters button" width="220"> |

The admin screens follow the interactive prototypes in [docs/ui-prototypes](docs/ui-prototypes) (open `index.html`).

## Prerequisites

- **Docker** with Compose v2 (Docker Desktop on Windows/macOS). SQL Server needs about 2 GB of RAM.
- For running without Docker for the app, or for the tests: **.NET 10 SDK or later** and **Node 22** (22.12 or later) with npm.

## Run with Docker

```bash
cp .env.example .env        # demo SA password for a local machine only
docker compose up --build
```

The first start builds the images, creates the database and loads the sample catalog: 17 categories and 100 products. That is the brief's catalog with more products in each category, plus a **Tree Depth Demo** branch that goes down to level 10, the maximum, with two products per level: try adding a subcategory to "Tree Depth Level 10" in the admin to see the limit.

| What | URL |
| --- | --- |
| Storefront | http://localhost:8080 |
| Admin | http://localhost:8080/admin |
| API | http://localhost:5080/api/categories/tree |
| API reference (Scalar) | http://localhost:5080/scalar |
| Health | http://localhost:5080/health |

Stop with `Ctrl+C`; `docker compose down -v` also deletes the data, so the next start seeds again.

To start completely from scratch, also remove the images Compose built (and, optionally, the SQL Server image and the build cache):

```bash
docker compose down -v --rmi local    # containers, database volume and the api/web images
docker compose down -v --rmi all      # the same, plus the SQL Server image (about 2 GB, downloaded again on the next start)
docker builder prune                  # optional: the build cache left by the image builds
```

## Run locally (API and frontend outside Docker)

```bash
cp .env.example .env              # if not done yet
docker compose up -d db           # SQL Server only, on localhost:1433

dotnet tool restore               # local dotnet-ef, only needed for migrations
dotnet run --project backend/src/ProductCatalog.Api
```

The API listens on http://localhost:5080, migrates and seeds the database on first start (Development only) and serves the API reference at http://localhost:5080/scalar. Its connection string for this setup is in `appsettings.Development.json` and uses the same demo password as `.env.example`.

In a second terminal:

```bash
cd frontend
npm ci
npm run dev                       # http://localhost:5173, proxies /api to http://localhost:5080
```

## Tests and checks

```bash
dotnet test backend/ProductCatalog.slnx --filter "Category!=Integration"   # unit tests, no Docker
dotnet test backend/ProductCatalog.slnx                                    # all tests; Docker must be running
dotnet format backend/ProductCatalog.slnx --verify-no-changes

cd frontend
npm run test
npm run lint
npm run build
```

Integration tests start their own SQL Server container (Testcontainers) and reset it between tests (Respawn); they never touch the Compose database.

### Continuous integration

GitHub Actions ([.github/workflows/ci.yml](.github/workflows/ci.yml)) runs the same checks on every push to `main` or a `feat/**` branch and on pull requests to `main`: the backend build, format check, unit and integration tests; the frontend tests, lint and build; and a build of both Docker images. Nothing is deployed.

## Project layout

```
backend/
  src/
    ProductCatalog.Domain           entities and the category tree rules (no dependencies)
    ProductCatalog.Application      services, DTOs, Result/Error, repository ports
    ProductCatalog.Infrastructure   EF Core DbContext, migrations, repositories, seed
    ProductCatalog.Api              controllers, error mapping, composition root
  tests/
    ProductCatalog.UnitTests         Domain and Application
    ProductCatalog.IntegrationTests  persistence and HTTP against SQL Server in a container
frontend/
  src/api, composables, components, views, styles
docs/                                spec, design docs, ADRs, tasks, API contract, UI prototypes
docker-compose.yml                   db + api + web
```

## API in one glance

| Method | Path | Purpose |
| --- | --- | --- |
| GET | `/api/categories/tree` | Category tree with product counts |
| GET | `/api/categories/{id}` | One category |
| POST / PUT / DELETE | `/api/categories`, `/api/categories/{id}` | Create, rename, delete (blocked while not empty) |
| PUT | `/api/categories/{id}/parent` | Move a category (no cycles, at most 10 levels) |
| GET | `/api/products?categoryIds=2&categoryIds=7&search=card` | Products in the selected categories and their subcategories |
| GET | `/api/products/{id}` | Product details with its category path |
| POST / PUT / DELETE | `/api/products`, `/api/products/{id}` | Create, update, delete |
| PUT | `/api/products/{id}/category` | Move a product to another category |

Errors are ProblemDetails with a stable `code` (for example `category.max_depth_exceeded`). The full contract is in [docs/api.md](docs/api.md).

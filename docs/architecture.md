# Architecture

How the Product Catalog is built. Decisions are in [adr/](adr); feature designs are in [design/](design); the API contract is in [api.md](api.md).

Guiding constraint: the challenge is timeboxed to 3–4 hours. Every layer, package and pattern below has to pay for itself in that time. When in doubt, the simpler option wins and the trade-off goes to `DECISIONS.md`.

## Overview

```mermaid
flowchart LR
  browser["Browser<br/>Vue 3 SPA"] -->|"/ and /admin"| web["web: nginx<br/>static files + /api proxy"]
  web -->|"/api/*"| api["api: ASP.NET Core 10<br/>Web API controllers"]
  api -->|EF Core 10| db[("db: SQL Server 2022")]
```

One SPA with two routes: the **storefront** (`/`) for customers and the **admin** (`/admin`) for Bob. One API. One database. Everything starts with `docker compose up --build`.

## Repository layout

```
product-catalog/
├── backend/
│   ├── ProductCatalog.slnx
│   ├── Directory.Build.props        # net10.0, C# 14, nullable, warnings as errors
│   ├── Directory.Packages.props     # central package versions
│   ├── nuget.config
│   ├── Dockerfile
│   ├── src/
│   │   ├── ProductCatalog.Domain/          # entities + tree rules, no packages
│   │   ├── ProductCatalog.Application/     # services, DTOs, ports, Result<T>
│   │   ├── ProductCatalog.Infrastructure/  # EF Core, repositories, migrations, seed
│   │   └── ProductCatalog.Api/             # controllers, ProblemDetails, OpenAPI
│   └── tests/
│       ├── ProductCatalog.UnitTests/         # Domain + Application
│       └── ProductCatalog.IntegrationTests/  # Testcontainers SQL Server + WebApplicationFactory
├── frontend/                        # Vue 3 + Vite + TypeScript, Vitest
├── docs/                            # spec, design, adr, tasks, genai, ui-prototypes (this folder)
├── docker-compose.yml
├── .env.example
├── global.json                      # SDK roll-forward + Microsoft.Testing.Platform runner (DD-04 §6)
├── dotnet-tools.json                # local dotnet-ef
├── .gitattributes                   # LF line endings
├── .editorconfig
├── CLAUDE.md                        # working rules for the AI assistant
├── README.md
└── DECISIONS.md
```

## Layers and the dependency rule

Four .NET projects, dependencies point inward ([ADR-0002](adr/0002-four-layer-solution.md)).

```mermaid
flowchart TB
  subgraph solution[".NET solution"]
    api["Api<br/>controllers, ProblemDetails, OpenAPI, composition root"]
    infra["Infrastructure<br/>CatalogDbContext, repositories, migrations, seed"]
    app["Application<br/>CategoryService, ProductService, DTOs, ports"]
    domain["Domain<br/>Category, Product, CategoryTree rules"]
    api --> app
    api --> infra
    infra -->|implements ports| app
    app --> domain
  end
  infra --> db[("SQL Server")]
```

| Project | Holds | Rule |
| --- | --- | --- |
| Domain | `Category`, `Product`, `ProductDetails`, `CategoryTree` (depth / cycle checks, answers with `TreeCheck`), `DomainException` | No NuGet packages. Pure C#, fully unit tested. |
| Application | `CategoryService` (including the storefront tree), `ProductService`, request/response records, `ICategoryRepository`, `IProductRepository`, `Result<T>` / `Error`, `CategoryErrors` / `ProductErrors`, `AddApplication()` | No EF Core, no ASP.NET Core. One package: `Microsoft.Extensions.DependencyInjection.Abstractions` for `AddApplication()`. |
| Infrastructure | `CatalogDbContext`, entity configurations, repositories, migrations, `CatalogSeeder`, `DatabaseInitializer`, `AddInfrastructure()` | Implements the ports. Translates unique-index and FK violations into `Error.Conflict` with the documented code. |
| Api | `Program.cs`, `CategoriesController`, `ProductsController`, result → HTTP mapping, global exception handler, health check | Never returns entities. Composition root. |

Not used, on purpose: MediatR, AutoMapper, generic repository, `IUnitOfWork`, CQRS split, FluentValidation ([ADR-0006](adr/0006-controllers-and-explicit-services.md)).

## Request flow

1. A controller action binds the request record. `[ApiController]` validates its DataAnnotations and rejects malformed input with 400 before any code runs.
2. The action calls an application service.
3. The service loads what the rule needs (for category writes: **all categories**, which is a few dozen rows), asks the domain to apply the change (`CategoryTree.CanMove(...)`, `category.Rename(...)`), and saves through the repository.
4. The service returns `Result<T>`; the action maps it to `200/201/204` or a ProblemDetails ([ADR-0005](adr/0005-result-pattern-problem-details.md)).

| ErrorType | HTTP | Example codes |
| --- | --- | --- |
| Validation | 400 | `validation`, `category.cycle` |
| NotFound | 404 | `category.not_found`, `product.not_found` |
| Conflict | 409 | `category.name_taken`, `category.not_empty`, `product.slug_taken` |
| RuleViolation | 422 | `category.max_depth_exceeded` |

Unexpected exceptions go to a global handler: ProblemDetails 500 with a trace id, no stack trace.

## Data model

SQL Server through EF Core code-first migrations ([ADR-0003](adr/0003-sql-server-ef-core.md)). The tree is an adjacency list ([ADR-0004](adr/0004-adjacency-list-category-tree.md)).

```mermaid
erDiagram
  Categories ||--o{ Categories : "parent of"
  Categories ||--o{ Products : contains
  Categories {
    int Id PK
    nvarchar_100 Name UK "case-insensitive"
    int ParentId FK "null = top level"
    datetime2 CreatedAt
    datetime2 UpdatedAt
  }
  Products {
    int Id PK
    nvarchar_100 Slug UK
    nvarchar_150 Name
    nvarchar_2000 Description "nullable"
    decimal_10_2 PriceMin
    decimal_10_2 PriceMax
    nvarchar_500 ImageUrl "nullable"
    int CategoryId FK
    datetime2 CreatedAt
    datetime2 UpdatedAt
  }
```

| Item | Detail | Why |
| --- | --- | --- |
| Ids | `int IDENTITY` | Small catalog, readable URLs and logs, simple seed. No distributed writers. |
| `UX_Categories_Name` | Unique index on `Name` with the default case-insensitive collation (`SQL_Latin1_General_CP1_CI_AS`) | The database is the final judge of AC-2, so two simultaneous creates cannot both win. |
| `FK_Categories_Parent` | `ParentId → Categories.Id`, `ON DELETE NO ACTION` | AC-6: no cascade. SQL Server also forbids cascade on self-references. |
| `CK_Categories_NotOwnParent` | `CHECK (ParentId IS NULL OR ParentId <> Id)` | Cheap guard for the simplest cycle. Deeper cycles are blocked in the domain. |
| `IX_Categories_ParentId` | Non-unique index | Children lookups and the FK check on delete. |
| `UX_Products_Slug` | Unique index | Product code from the sample JSON; stable key for the seed. |
| `FK_Products_Category` | `CategoryId → Categories.Id`, `ON DELETE NO ACTION`, `NOT NULL` | AC-6 and AC-7: a product always has exactly one category. |
| `IX_Products_CategoryId` | Non-unique index | The storefront filter `WHERE CategoryId IN (...)`. |
| `CK_Products_Price` | `CHECK (PriceMin >= 0 AND PriceMax >= PriceMin)` | Same rule as the domain, enforced twice. |
| Depth / level | **Not stored.** Computed from the in-memory tree on each write | One source of truth; a move would otherwise rewrite the level of a whole subtree. |
| Timestamps | `CreatedAt`, `UpdatedAt` (UTC, from the injected `TimeProvider`) | Cheap and useful in the admin and for troubleshooting. |

The full table design, DDL and seed mapping are in [DD-01](design/DD-01-category-management.md), [DD-02](design/DD-02-products-and-storefront.md) and [DD-04](design/DD-04-runtime-and-quality.md).

## Frontend structure

Vue 3 (Composition API, `<script setup>`), Vite, TypeScript, Vue Router and Element Plus, themed with the design tokens from [`DESIGN-hp.md`](DESIGN-hp.md) through CSS variables. No Pinia ([ADR-0007](adr/0007-vue-element-plus-no-store.md)). Details in [DD-03](design/DD-03-frontend.md).

| Folder | Content |
| --- | --- |
| `src/api` | `http.ts` (fetch wrapper, ProblemDetails → `ApiError`), `categories.ts`, `products.ts`, `types.ts` |
| `src/composables` | `useCategoryTree` (build tree, descendants, level, height), `useAsync` (loading / error state) |
| `src/components` | `CategoryFilter.vue` (`el-tree` with checkboxes + chips), `ProductCard.vue`, `ProductDetailDrawer.vue`, `CategoryFormDialog.vue`, `MoveCategoryDialog.vue`, `ProductFormDialog.vue`, `MoveProductDialog.vue`. Confirmations and toasts use `ElMessageBox` / `ElMessage`, so there are no custom dialog or toast components. |
| `src/views` | `StorefrontView.vue`, `AdminView.vue` |
| `src/styles` | `tokens.css` (page chrome: colors, type, spacing), `element-theme.css` (Element Plus CSS variables from the same tokens), `base.css` |

## Testing pyramid

[ADR-0008](adr/0008-testing-strategy.md).

| Level | Project | Tools | What it proves |
| --- | --- | --- | --- |
| Unit | `ProductCatalog.UnitTests` | xUnit v3, Shouldly, NSubstitute, `FakeTimeProvider` | Tree rules (depth 10, cycles), entity invariants, service decisions and error codes |
| Integration | `ProductCatalog.IntegrationTests` | Testcontainers (`Testcontainers.MsSql`, collection fixture), `WebApplicationFactory`, Respawn | Real SQL Server: migrations, unique indexes, FKs without cascade, the filter query, the seed, HTTP status codes; plus pure tests of the seed parser and error mapping |
| Frontend | `frontend/src/**/*.spec.ts` | Vitest, Vue Test Utils | Tree selection and descendant logic, product filter, form validation |

Integration tests carry `[Trait("Category", "Integration")]` so the unit suite runs without Docker.

## Runtime

[DD-04](design/DD-04-runtime-and-quality.md).

| Service | Image | Port (host) | Notes |
| --- | --- | --- | --- |
| `db` | `mcr.microsoft.com/mssql/server:2022-latest` | 1433 | Volume `mssql-data`; health check with `sqlcmd` |
| `api` | built from `backend/Dockerfile` | 5080 | Waits for healthy `db`; applies migrations and seeds when the database is empty; `GET /health`; OpenAPI + Scalar at `/scalar` in Development |
| `web` | built from `frontend/Dockerfile` (nginx) | 8080 | Serves the SPA with history fallback; proxies `/api` to `api` |

Secrets (SA password, connection string) come from `.env` (git-ignored); `.env.example` has demo values.

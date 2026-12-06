# DD-04 — Runtime, seed and quality

- Status: Approved
- Spec: docs/spec/user-stories.md (AC-13, plus "straightforward local startup")
- Related ADRs: ADR-0003, ADR-0008

## 1. Goal and scope
`docker compose up --build` starts database, API and SPA with seeded data. Tests run with one command each. Out of scope: CI pipeline, cloud deployment, observability stack (see production readiness in [improvements.md](../improvements.md)).

## 2. Docker Compose

```yaml
services:
  db:
    image: mcr.microsoft.com/mssql/server:2022-latest
    environment:
      ACCEPT_EULA: "Y"
      MSSQL_SA_PASSWORD: ${MSSQL_SA_PASSWORD:?Copy .env.example to .env}
    ports: ["1433:1433"]
    volumes: [mssql-data:/var/opt/mssql]
    healthcheck:
      test: ["CMD-SHELL", "/opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P \"$${MSSQL_SA_PASSWORD}\" -Q 'SELECT 1' || exit 1"]
      interval: 10s
      retries: 12
      start_period: 20s
  api:
    build: ./backend
    environment:
      ASPNETCORE_ENVIRONMENT: Development
      ConnectionStrings__Catalog: Server=db;Database=ProductCatalog;User Id=sa;Password=${MSSQL_SA_PASSWORD};TrustServerCertificate=True
    ports: ["5080:8080"]
    depends_on: { db: { condition: service_healthy } }
    healthcheck: { test: ["CMD-SHELL", "curl -fs http://localhost:8080/health || exit 1"], interval: 5s, retries: 20 }
  web:
    build: ./frontend
    ports: ["8080:80"]
    depends_on: { api: { condition: service_healthy } }
volumes:
  mssql-data:
```

(Sketch for review; the real file is written in T50. `sa` is acceptable for a local demo only.)

| Service | Image / build | Notes |
| --- | --- | --- |
| db | SQL Server 2022 Developer | ~2 GB RAM. Data persists in a named volume; `docker compose down -v` resets. |
| api | Multi-stage: `mcr.microsoft.com/dotnet/sdk:10.0` → `aspnet:10.0` | Non-root user. The runtime stage installs `curl`, which the `aspnet` image does not include and the health check needs. Startup in Development: `DatabaseInitializer` runs `Database.MigrateAsync()` then `CatalogSeeder.SeedAsync()` (seed only when `Categories` is empty). |
| web | Multi-stage: `node:22` build → `nginx:alpine` | `try_files $uri /index.html` for history routing; `location /api/ { proxy_pass http://api:8080; }`. |

Local development without Docker for the app: run `db` only (`docker compose up db`), `dotnet run` the API, `npm run dev` the frontend (Vite proxy `/api` → `http://localhost:5080`).

## 3. Seed
- `Infrastructure/Persistence/Seed/catalog-seed.json` (embedded resource) is a list of top-level categories: the brief's catalog, extended at the developer's request (T60, T61) to 20 products per leaf category with the same placeholder images, and a **Tree Depth Demo** branch that reaches level 10 with two products per level, so the depth limit can be shown in a demo.
- `CatalogSeeder` walks it recursively: a node with `children` is a category (parent = enclosing node); a node with `id` is a product in the enclosing category. Categories are saved one by one, depth first, so each child gets its parent's id.
- `PriceRangeParser` reads `"$15 - $100"` into `PriceMin = 15`, `PriceMax = 100` (invariant culture); anything else throws `FormatException`. `id` becomes `Slug`; `image` becomes `ImageUrl`. Timestamps come from the injected `TimeProvider`.
- Idempotent: runs only when there are no categories. One transaction.
- Result: 17 categories and 100 products: the brief's 7 categories with 80 products (11 from the brief, 69 added) and the 10 demo categories with 20 products. Depth-first insertion gives the ids used in the docs: Print Products 1, Business 2, Business Essentials 3, Marketing Materials 4, Publishing & Custom 5, Publishing & Stationery 6, Specialty & Custom 7; the demo branch follows with ids 8 to 17.

## 4. Configuration
- `.env` (git-ignored) with `MSSQL_SA_PASSWORD`; `.env.example` with a demo value that satisfies SQL Server's password policy.
- `appsettings.json` holds no secrets. `ConnectionStrings:Catalog` comes from the environment (or user secrets / `appsettings.Development.json` with the local demo password for `dotnet run`).
- `Database:InitializeOnStartup` (default `true`) lets the integration test factory turn off migration and seed at startup.
- `TimeProvider.System` registered as a singleton; tests use `FakeTimeProvider`.
- Design-time: `CatalogDbContextFactory` (Infrastructure) gives `dotnet ef` a context without running the API; `dotnet-ef` is a local tool (`dotnet-tools.json`, `dotnet tool restore`).

## 5. Quality gates
| Gate | Command |
| --- | --- |
| Build, zero warnings | `dotnet build backend/ProductCatalog.slnx` (`TreatWarningsAsErrors`) |
| Unit tests (no Docker) | `dotnet test backend/ProductCatalog.slnx --filter "Category!=Integration"` |
| All tests (Docker running) | `dotnet test backend/ProductCatalog.slnx` |
| Format | `dotnet format backend/ProductCatalog.slnx --verify-no-changes` |
| Frontend | `npm run test`, `npm run lint`, `npm run build` (vue-tsc type check) |

## 6. Testing infrastructure
- **Test runner**: xUnit v3 (4.x) runs on Microsoft.Testing.Platform only. The root `global.json` selects it for `dotnet test` (`"test": { "runner": "Microsoft.Testing.Platform" }`); the VSTest packages (`Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`) are not used.
- **Zero selected tests**: Microsoft.Testing.Platform fails a test project that ran no test (exit code 8). With the unit filter, a project whose tests are all `Integration` would fail the run, so both test projects set `<TestingPlatformCommandLineArguments>--ignore-exit-code 8</TestingPlatformCommandLineArguments>`.
- **`SqlServerFixture`** starts one `MsSqlContainer` (`mcr.microsoft.com/mssql/server:2022-latest`), applies the migrations once and creates the Respawn checkpoint (keeps `__EFMigrationsHistory`). It is an xUnit **collection fixture** (`[Collection("SqlServer")]` on every database test class), not an assembly fixture: an assembly fixture would start the container for any selected test in the project, including the pure ones that must run without Docker. Database tests share one collection, so they run one at a time against the same database.
- Each database test class implements `IAsyncLifetime` and calls `fixture.ResetAsync()` (Respawn) before every test, so each test starts from empty tables.
- **`CatalogApiFactory : WebApplicationFactory<Program>`** replaces `ConnectionStrings:Catalog` with the container's and sets `Database:InitializeOnStartup=false`; tests create their data through the API or builders, except the tests that need the sample data, which call `CatalogSeeder` directly.
- A few tests in the integration project need no database (seed price parser, error mapping). They carry no trait and run with the unit filter.

## 7. Risks and open questions
- Apple Silicon: the SQL Server image is amd64 only; it runs under Rosetta in Docker Desktop. Documented in README.
- First `docker compose up` and first integration run download ~1.5 GB.
- SDK: the projects target `net10.0`; `global.json` allows a newer SDK (`rollForward: latestMajor`), so a machine with only a later SDK still builds, as long as the .NET 10 runtime is installed to run the tests and the API.
- `core.autocrlf=true` on Windows turns files into CRLF and breaks `dotnet format --verify-no-changes`; the root `.gitattributes` keeps LF.
- npm 10.9 crashed while resolving this dependency tree (`Cannot read properties of null (reading 'edgesOut')`); npm 11 (`npx npm@11 install`) worked. T50 checks that `npm ci` in the `node:22` image works with the committed lock file.

## 8. Task breakdown
T00 — Solution and tooling, T11 — Persistence and seed, T12 — API host, T30 — Integration tests, T50 — Docker Compose, T51 — README and DECISIONS, T52 — Final review.

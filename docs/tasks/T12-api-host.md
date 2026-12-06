# T12 — API host: composition root, error mapping, health and OpenAPI

- Phase: 1 — Core
- Estimate: 20 min
- Depends on: T11
- Runs in parallel with: T40
- Agent: main session
- Design: ADR-0005, ADR-0006, DD-04 §2 and §4, api.md (error catalog, operational endpoints)

## Goal
Write the real `Program.cs` and the shared HTTP helpers, so T20 and T21 only add controllers. After this task the API starts, migrates and seeds in Development, answers `/health`, serves OpenAPI and Scalar, and maps any `Result` or exception to the documented ProblemDetails.

## Context
- Spec: AC-13 (seed on first start)
- Design: api.md (ProblemDetails with `code`, error catalog, `/health`, `/openapi/v1.json`, `/scalar`); DD-04 §2 (startup migrate and seed in Development), §4 (configuration)
- ADRs: ADR-0005 (Result → ProblemDetails, global handler), ADR-0006 (controllers, `this.ToActionResult(result)`)
- Contracts: `AddApplication()` (T01), `AddInfrastructure(...)` and `DatabaseInitializer` (T11)

## Scope — files you may create or change
- `backend/src/ProductCatalog.Api/Program.cs`: controllers with camelCase JSON; `InvalidModelStateResponseFactory` that adds `code: "validation"` to the automatic 400; `AddProblemDetails` + `GlobalExceptionHandler`; `AddApplication()`, `AddInfrastructure(ConnectionStrings:Catalog)`, `TimeProvider.System`; health checks with the `CatalogDbContext` check at `/health`; OpenAPI + Scalar in Development; `DatabaseInitializer` at startup when Development and `Database:InitializeOnStartup` is true (default)
- `backend/src/ProductCatalog.Api/Http/**`: `ResultExtensions` (`ToActionResult`, `ToCreatedResult`, `ToProblem`), `GlobalExceptionHandler`
- `backend/src/ProductCatalog.Api/appsettings*.json`, `Properties/launchSettings.json` (port 5080, no secrets)
- `backend/tests/ProductCatalog.IntegrationTests/Fixtures/CatalogApiFactory.cs` (container connection string, `Database:InitializeOnStartup=false`)
- `backend/tests/ProductCatalog.IntegrationTests/Api/HostTests.cs`, `Api/ResultMappingTests.cs`

## Out of scope
- Controllers and their actions (T20, T21)
- Authentication (ADR-0009), CORS (the SPA uses relative `/api` URLs)

## Tests to write first (red)
- Pure, no trait: `ToProblem_MapsErrorTypesToStatusCodes` (Validation 400, NotFound 404, Conflict 409, RuleViolation 422, `code` and `traceId` present)
- Integration: `GetHealth_WhenDatabaseIsUp_Returns200`, `GetOpenApiDocument_InDevelopment_Returns200`

## Definition of done
- [ ] Tests above written first and seen failing, then passing
- [ ] `dotnet run` against `docker compose up db` migrates, seeds and serves `/scalar`
- [ ] Zero build warnings; `dotnet format` clean
- [ ] Only files inside Scope changed
- [ ] One commit `[T12] <summary>` (tests and code together); merge into `main`, push the branch and `main`; tag `phase-1-core`, pushed
- [ ] Short report: files changed, tests added, decisions taken, open questions

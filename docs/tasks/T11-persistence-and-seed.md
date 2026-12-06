# T11 — Persistence: DbContext, migration, repositories and seed

- Phase: 1 — Core
- Estimate: 30 min
- Depends on: T10
- Runs in parallel with: T40
- Agent: main session (high effort: Testcontainers)
- Design: architecture.md (data model), DD-01 §3–§4, DD-02 §3–§4, DD-04 §3 and §6

## Goal
Map the entities to SQL Server with every constraint, create the initial migration, implement both repositories and the idempotent seeder, and build the SQL Server test fixture the other integration tests reuse.

## Context
- Spec: AC-2, AC-6, AC-7, AC-9, AC-10, AC-13
- Design: DD-01 §4 and DD-02 §4 (tables, indexes, constraints), DD-01 §3 and DD-02 §3 (repository contracts and error mapping), DD-04 §3 (seed rules), DD-04 §6 (fixture, Respawn, collection)
- ADRs: ADR-0003, ADR-0004, ADR-0008
- Contracts: `ICategoryRepository`, `IProductRepository`, `CategoryErrors`, `ProductErrors` (T01); entity behavior (T10)
- Database test classes: `[Collection("SqlServer")]`, `[Trait("Category", "Integration")]`, `IAsyncLifetime` whose `InitializeAsync` calls `fixture.ResetAsync()`; data created through `Category.Create` / `Product.Create`, never raw SQL.

## Scope — files you may create or change
- `backend/src/ProductCatalog.Infrastructure/**`:
  - `Persistence/CatalogDbContext.cs`, `Persistence/Configurations/**` (including the UTC `DateTimeOffset` ↔ `datetime2(0)` converter), `Persistence/CatalogDbContextFactory.cs` (design-time factory for `dotnet ef`)
  - `Persistence/Migrations/**` (`InitialCreate`, generated with the local `dotnet-ef`)
  - `Persistence/Seed/catalog-seed.json` (the brief's sample JSON, unchanged, embedded resource), `Persistence/Seed/PriceRangeParser.cs`, `Persistence/Seed/CatalogSeeder.cs`
  - `Persistence/DatabaseInitializer.cs` (migrate, then seed when empty; called by T12 at startup)
  - `Repositories/CategoryRepository.cs`, `Repositories/ProductRepository.cs`
  - `DependencyInjection.cs`: `AddInfrastructure(string connectionString)` (DbContext, repositories, seeder, initializer)
  - `ProductCatalog.Infrastructure.csproj` (embedded resource only)
- `.editorconfig` (root): private constants and static readonly fields are PascalCase; the T00 rule asked for `_` on them
- `backend/tests/ProductCatalog.IntegrationTests/Fixtures/SqlServerFixture.cs`, `Fixtures/SqlServerCollection.cs`
- `backend/tests/ProductCatalog.IntegrationTests/Persistence/**`

## Out of scope
- `Program.cs`, startup wiring and `CatalogApiFactory` (T12)
- Service logic (T20, T21); any change to the T01 contracts (report instead)

## Tests to write first (red) — from DD-01 §6, DD-02 §6 and DD-04 §3
- Database (Integration):
  - `Migration_CreatesCaseInsensitiveUniqueNameIndex` (AC-2: inserting `business` after `Business` fails)
  - `DeleteCategory_WithChild_IsRejectedByForeignKey`, `DeleteCategory_WithProduct_IsRejectedByForeignKey` (AC-6)
  - `CategorySaveChanges_WhenNameTakenIgnoringCase_ReturnsNameTaken` (AC-2)
  - `ProductSaveChanges_WhenSlugTaken_ReturnsSlugTaken` (AC-7)
  - `ListAsync_FiltersByCategoryIdsAndSearch_OrderedByName`, `ListAsync_WithEmptyCategoryIds_ReturnsNothing` (AC-10)
  - `CountProductsByCategoryAsync_ReturnsOwnProductsPerCategory` (AC-9)
  - `Seed_OnEmptyDatabase_Creates7CategoriesAnd11Products`, `Seed_RunTwice_DoesNothingSecondTime` (AC-13)
- Pure, no trait (run with the unit filter, no Docker): `Parse_ReadsMinAndMaxFromPriceRange` (AC-13), `Parse_WithUnexpectedText_ThrowsFormatException`

## Definition of done
- [ ] Tests above written first and seen failing (stubs throw, no migration yet), then passing with Docker running
- [ ] `dotnet test --filter "Category!=Integration"` runs the parser tests without starting a container
- [ ] Zero build warnings; `dotnet format` clean
- [ ] Only files inside Scope changed
- [ ] One commit `[T11] <summary>` (tests and code together); merge into `main`, push the branch and `main`
- [ ] Short report: files changed, tests added, decisions taken, open questions

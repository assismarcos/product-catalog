# T30 — API integration tests with Testcontainers

- Phase: 3 — Verification
- Estimate: 25 min
- Depends on: T20, T21
- Runs in parallel with: T41 or T42
- Agent: main session (high effort: Testcontainers)
- Design: DD-01 §6, DD-02 §6, DD-04 §6, ADR-0008, api.md

## Goal
Prove the HTTP contract end to end against a real SQL Server container: status codes, error codes, constraints, the seed and the storefront filter.

## Context
- Spec: AC-1 to AC-11, AC-13
- Design: DD-01 §6 and DD-02 §6 (integration lists), DD-04 §6 (fixture and factory), api.md (status and error codes)
- ADRs: ADR-0008
- Contracts: `SqlServerFixture`, `SqlServerCollection` (T11); `CatalogApiFactory` (T12). Startup seeding is off in the factory, so tests that need the sample data call `CatalogSeeder` in their Arrange step; the others create data through the API.
- Test classes: `[Collection("SqlServer")]`, `[Trait("Category", "Integration")]`, reset with Respawn before each test.

## Scope — files you may create or change
- `backend/tests/ProductCatalog.IntegrationTests/Api/CategoriesApiTests.cs`, `Api/ProductsApiTests.cs`, `Api/ApiTestBase.cs` (shared client and seed helpers)
- Added with the developer's OK after a test found the bug: `backend/src/ProductCatalog.Api/Http/ValidationProblemResponse.cs` and `Program.cs` (T12). The automatic 400 returned C# names (`Name`) as `errors` keys for request records; it now returns JSON names (`name`).

## Out of scope
- Production code: a failing test that reveals a bug is reported, and the fix goes to the owning task's area with the developer's OK

## Tests to write first (red) — from DD-01 §6 and DD-02 §6
- `PostCategory_WithBlankName_Returns400WithValidationCode` (AC-1)
- `PostCategory_DuplicateNameDifferentCase_Returns409` (AC-2)
- `PostCategory_UnderLevel10_Returns422` (AC-5)
- `PutCategoryParent_ToDescendant_Returns400` (AC-4)
- `PutCategoryParent_ThatExceedsDepth_Returns422` (AC-5)
- `DeleteCategory_WithProducts_Returns409AndKeepsData`, `DeleteCategory_Empty_Returns204` (AC-6)
- `PostProduct_DuplicateSlug_Returns409` (AC-7)
- `PutProductCategory_MovesProduct` (AC-8)
- `GetTree_ReturnsSeededHierarchyWithTotals` (AC-9, AC-13)
- `GetProducts_WithBusinessAndSpecialty_ReturnsFourteenSeededProducts`, `GetProducts_WithoutFilter_ReturnsAllSeededProducts` (AC-10)
- `GetProduct_ReturnsCategoryPath` (AC-11)

These exercise code that already exists, so "red" here means each test is first run against a deliberately wrong expectation (or a temporarily broken rule) to prove it can fail.

## Definition of done
- [ ] Tests above pass with Docker running; each was seen failing once
- [ ] Zero build warnings; `dotnet format` clean
- [ ] Only files inside Scope changed
- [ ] One commit `[T30] <summary>` (tests and code together); merge into `main`, push the branch and `main`; tag `phase-3-verification`, pushed
- [ ] Short report: files changed, tests added, bugs found, open questions

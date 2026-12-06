# T21 — Products: service and endpoints

- Phase: 2 — Features
- Estimate: 25 min
- Depends on: T12
- Runs in parallel with: T20 (no shared files)
- Agent: main session or a subagent in its own worktree
- Design: DD-02 §2–§6, ADR-0004, ADR-0005, ADR-0006, api.md

## Goal
Implement `ProductService` (filtered list, detail with category path, create, update, move, delete) and `ProductsController` with its six actions.

## Context
- Spec: AC-7, AC-8, AC-10, AC-11
- Design: DD-02 §2 (read flow: drop unknown ids, expand descendants), §3 (contracts), §5 (rules and error codes), §6 (tests)
- ADRs: ADR-0004 (descendants in memory with `CategoryTree`), ADR-0005, ADR-0006
- Contracts: `ProductService` shape, records, `ProductErrors`, `IProductRepository`, `ICategoryRepository` (T01); `CategoryTree`, `Product`, `ProductDetails` (T10); `ToActionResult` / `ToCreatedResult` (T12). `ProductService` is already registered by `AddApplication()`.
- Unit tests substitute both repositories with NSubstitute and use `FakeTimeProvider`.

## Scope — files you may create or change
- `backend/src/ProductCatalog.Application/Products/ProductService.cs`
- `backend/src/ProductCatalog.Api/Controllers/ProductsController.cs`
- `backend/tests/ProductCatalog.UnitTests/Application/Products/**`

## Out of scope
- Categories and the tree endpoint (T20); `Program.cs` and `Http/**` (T12); HTTP-level tests (T30)

## Tests to write first (red) — from DD-02 §6
- `ListAsync_WithParentSelected_IncludesDescendantCategories` (AC-10)
- `ListAsync_WithTwoCategories_ReturnsUnion` (AC-10)
- `ListAsync_WithUnknownCategoryId_IgnoresIt`, `ListAsync_WithOnlyUnknownCategoryIds_ReturnsEmpty` (AC-10)
- `CreateAsync_WithMissingCategory_ReturnsNotFound` (AC-7)
- `CreateAsync_WithTakenSlug_ReturnsSlugTaken` (AC-7)
- `CreateAsync_WhenPriceMaxLowerThanMin_ReturnsValidation` (AC-7)
- `GetAsync_ReturnsCategoryPathFromRoot` (AC-11)
- `MoveAsync_ToMissingCategory_ReturnsNotFound` (AC-8)

## Definition of done
- [ ] Tests above written first and seen failing, then passing
- [ ] Controller actions are one line each: bind, call the service, map the result
- [ ] Zero build warnings; `dotnet format` clean
- [ ] Only files inside Scope changed
- [ ] One commit `[T21] <summary>` (tests and code together); merge into `main`, push the branch and `main`; tag `phase-2-features` after both T20 and T21, pushed
- [ ] Short report: files changed, tests added, decisions taken, open questions

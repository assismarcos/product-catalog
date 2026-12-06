# T20 — Categories: service and endpoints

- Phase: 2 — Features
- Estimate: 25 min
- Depends on: T12
- Runs in parallel with: T21 (no shared files)
- Agent: main session or a subagent in its own worktree
- Design: DD-01 §2–§6, ADR-0004, ADR-0005, ADR-0006, api.md

## Goal
Implement `CategoryService` (tree read, get, create, rename, move, delete) and `CategoriesController` with its six actions.

## Context
- Spec: AC-1 to AC-6, AC-9
- Design: DD-01 §2 (flow), §3 (contracts), §5 (rules and error codes), §6 (tests)
- ADRs: ADR-0004 (load all categories, check with `CategoryTree`), ADR-0005, ADR-0006
- Contracts: `CategoryService` shape, records, `CategoryErrors`, `ICategoryRepository` (T01); `CategoryTree` (T10); `ToActionResult` / `ToCreatedResult` (T12). `CategoryService` is already registered by `AddApplication()`.
- Unit tests substitute `ICategoryRepository` with NSubstitute and use `FakeTimeProvider`.

## Scope — files you may create or change
- `backend/src/ProductCatalog.Application/Categories/CategoryService.cs`
- `backend/src/ProductCatalog.Api/Controllers/CategoriesController.cs`
- `backend/tests/ProductCatalog.UnitTests/Application/Categories/**`

## Out of scope
- Products (T21); `Program.cs` and `Http/**` (T12; report if a change is needed); HTTP-level tests (T30)

## Tests to write first (red) — from DD-01 §6
- `CreateAsync_WhenNameExistsWithDifferentCase_ReturnsNameTaken` (AC-2)
- `CreateAsync_UnderMissingParent_ReturnsNotFound` (AC-1)
- `CreateAsync_UnderLevel10Parent_ReturnsMaxDepthExceeded` (AC-5)
- `RenameAsync_ToNameOfAnotherCategory_ReturnsNameTaken` (AC-3)
- `MoveAsync_IntoDescendant_ReturnsCycle` (AC-4)
- `MoveAsync_WhenSubtreeWouldPassLevel10_ReturnsMaxDepthExceeded` (AC-5)
- `MoveAsync_ToCurrentParent_ReturnsOkWithoutSaving` (AC-4)
- `DeleteAsync_WhenHasChildrenOrProducts_ReturnsNotEmptyWithCounts` (AC-6)
- `GetTreeAsync_ComputesTotalProductCountIncludingDescendants`, `GetTreeAsync_OrdersSiblingsByName` (AC-9)

## Definition of done
- [ ] Tests above written first and seen failing, then passing
- [ ] Controller actions are one line each: bind, call the service, map the result
- [ ] Zero build warnings; `dotnet format` clean
- [ ] Only files inside Scope changed
- [ ] One commit `[T20] <summary>` (tests and code together); merge into `main`, push the branch and `main`
- [ ] Short report: files changed, tests added, decisions taken, open questions

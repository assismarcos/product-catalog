# T10 — Domain: Category, CategoryTree and Product

- Phase: 1 — Core
- Estimate: 25 min
- Depends on: T01
- Runs in parallel with: T40
- Agent: main session (high effort: tree rules)
- Design: DD-01 §5, DD-02 §5, ADR-0004

## Goal
Implement the entity behavior and the tree rules behind the shapes from T01. After this task no create or move can break the depth or cycle rules, and no product can exist in an invalid state.

## Context
- Spec: AC-1, AC-3, AC-4, AC-5, AC-7, AC-8, AC-10, AC-11
- Design: DD-01 §5 (rules table, `CategoryTree` API, `TreeCheck`), DD-02 §5 (product invariants)
- ADRs: ADR-0004 (adjacency list, in-memory checks, `MaxDepth` only in `CategoryTree`)
- Contracts: Domain shapes from T01

## Scope — files you may create or change
- `backend/src/ProductCatalog.Domain/**` (bodies of the T01 shapes, plus a small internal guard helper if needed)
- `backend/tests/ProductCatalog.UnitTests/Domain/**`

## Out of scope
- New public members not in DD-01 §3 / DD-02 §3 (report instead)
- Persistence concerns (EF constructors stay private and parameterless)

## Tests to write first (red) — from DD-01 §6 and DD-02 §6
- `CategoryTreeTests`:
  - `Level_OfTopLevelCategory_IsOne` (AC-5)
  - `CanAddChild_WhenParentIsAtLevel9_ReturnsOk` / `CanAddChild_WhenParentIsAtLevel10_ReturnsMaxDepthExceeded` (AC-5)
  - `CanMove_WhenDeepestNodeEndsAtLevel10_ReturnsOk` / `CanMove_WhenSubtreeWouldReachLevel11_ReturnsMaxDepthExceeded` (AC-5)
  - `CanMove_UnderItself_ReturnsCycle`, `CanMove_UnderOwnDescendant_ReturnsCycle`, `CanMove_ToTopLevel_ReturnsOk` (AC-4)
  - `Descendants_ReturnsWholeSubtree` (AC-10), `Path_ReturnsAncestorsFromRoot` (AC-11)
- `CategoryTests`: `Create_TrimsName` (AC-1), `Rename_WithBlankName_ThrowsDomainException` (AC-3)
- `ProductTests`: `Create_WhenPriceMaxLowerThanMin_ThrowsDomainException`, `Create_WithNonHttpImageUrl_ThrowsDomainException` (AC-7), `MoveTo_ChangesCategoryAndUpdatedAt` (AC-8)

## Definition of done
- [ ] Tests above written first and seen failing (the shapes throw), then passing
- [ ] `CategoryTree.MaxDepth` is the only place the number 10 appears
- [ ] Zero build warnings; `dotnet format` clean
- [ ] Only files inside Scope changed
- [ ] One commit `[T10] <summary>` (tests and code together); merge into `main`, push the branch and `main`
- [ ] Short report: files changed, tests added, decisions taken, open questions

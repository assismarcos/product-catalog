# T01 — Contracts: entity shapes, ports, DTOs, Result and errors

- Phase: 0 — Foundation
- Estimate: 20 min
- Depends on: T00
- Runs in parallel with: —
- Agent: main session
- Design: DD-01 §3, DD-02 §3, ADR-0005, ADR-0006, api.md

## Goal
Put every shared type on `main` before the feature work starts, so T10, T11, T20, T21 and T40 build against stable contracts and T20 / T21 can run in parallel without touching the same files.

## Context
- Spec: `docs/spec/user-stories.md` (all criteria)
- Design: DD-01 §3 (category contracts, `CategoryTree` API, `TreeCheck`), DD-02 §3 (product contracts, `ProductDetails`)
- ADRs: ADR-0002 (where each type lives), ADR-0005 (`Result`, `Error`), ADR-0006 (services without interfaces, manual mapping)
- Every type and signature is copied from the design docs. A deviation is written back into the design doc in the same branch.

## Scope — files you may create or change
- `backend/src/ProductCatalog.Domain/` — **shapes only** (properties, constants, signatures; method bodies `throw new NotImplementedException()`, T10 implements them):
  - `Category.cs`, `Product.cs`, `ProductDetails.cs`, `CategoryTree.cs`, `TreeCheck.cs`
  - `DomainException.cs` (complete)
- `backend/src/ProductCatalog.Application/`:
  - `Common/Error.cs` (`ErrorType`, `Error` with factories), `Common/Result.cs` (`Result`, `Result<T>`) — complete
  - `Categories/`: request and response records, `CategoryNode`, `CategoryErrors`, `ICategoryRepository`, `CategoryService` (shape)
  - `Products/`: request and response records, `CategoryRef`, `ProductErrors`, `IProductRepository`, `ProductService` (shape)
  - `DependencyInjection.cs`: `AddApplication()` registers `CategoryService` and `ProductService` (scoped)
  - `ProductCatalog.Application.csproj` and `backend/Directory.Packages.props`: add `Microsoft.Extensions.DependencyInjection.Abstractions`, the only package `AddApplication()` needs (no EF Core, no ASP.NET Core)
- `backend/tests/ProductCatalog.UnitTests/Application/Common/**`

## Out of scope
- Entity and tree behavior (T10), EF Core and repositories (T11), `Program.cs` (T12), service bodies (T20, T21), controllers (T20, T21)

## Tests to write first (red)
- `Success_ExposesValueAndNoError`
- `Failure_ExposesErrorAndIsNotSuccess`
- `Value_WhenFailed_ThrowsInvalidOperationException`
- `ImplicitConversion_FromError_ReturnsFailure`
- `ImplicitConversion_FromValue_ReturnsSuccess`

## Definition of done
- [ ] Tests above written first and seen failing, then passing
- [ ] Every signature matches DD-01 §3 and DD-02 §3
- [ ] Zero build warnings; `dotnet format` clean
- [ ] Only files inside Scope changed
- [ ] One commit `[T01] <summary>` (tests and code together); merge into `main`, push the branch and `main`; tag `phase-0-foundation`, pushed
- [ ] Short report: files changed, tests added, decisions taken, open questions

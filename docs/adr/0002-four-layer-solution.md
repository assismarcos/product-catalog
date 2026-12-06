# 0002 — Use a four-project layered solution with two test projects

- Status: Accepted
- Date: 2026-12-06

## Context
The interesting logic is small but real: unique names, single parent, cycle prevention, depth ≤ 10, no-cascade delete. It must be testable without a database and easy to explain. The timebox is 3–4 hours, so every project and abstraction has a cost.

## Decision
Four projects under `backend/src/`: `ProductCatalog.Domain` (no packages), `ProductCatalog.Application` (services, DTOs, ports, `Result<T>`), `ProductCatalog.Infrastructure` (EF Core) and `ProductCatalog.Api` (controllers, composition root). Dependencies point inward. Repositories are **specific** (`ICategoryRepository`, `IProductRepository`), not generic.

Only **two** test projects: `ProductCatalog.UnitTests` (Domain + Application, folders per layer) and `ProductCatalog.IntegrationTests` (Infrastructure + API against a real SQL Server, plus the few pure tests of their helpers, see ADR-0008).

## Alternatives considered
- Single API project with folders — fastest to start, but the tree rules end up next to `DbContext` and are harder to unit test and to defend in review.
- Vertical slices — good with many features; here there are two (categories, products) and it adds a pattern without payoff.
- One test project per layer (six projects) plus architecture tests — more structure than a 3–4 hour scope can justify. Layering is kept by project references instead.

## Consequences
- Positive: the tree rules are pure C# with fast unit tests; Infrastructure can change without touching rules; reviewers recognize the shape immediately.
- Negative / accepted trade-offs: four `.csproj` files and three hops per request for a small app. Without NetArchTest, nothing but the project references stops a wrong dependency (acceptable at this size; listed as a future improvement).

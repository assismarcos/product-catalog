# 0008 — Test rules with unit tests and persistence/HTTP with Testcontainers SQL Server

- Status: Accepted
- Date: 2026-12-06

## Context
The brief asks for "automated tests covering what matters most". What matters most: the category rules (unique, single parent, no cycles, depth ≤ 10, no-cascade delete) and the storefront filter (union + descendants). Half of those rules are enforced by the database (unique index, FK), which a mock cannot prove.

## Decision
- **Unit tests** (`ProductCatalog.UnitTests`, xUnit v3 + Shouldly + NSubstitute + `FakeTimeProvider`): `CategoryTree` depth and cycle rules at the 9/10/11 boundaries, entity invariants, `Result`, service error codes.
- **Integration tests** (`ProductCatalog.IntegrationTests`): one SQL Server container per test run via `Testcontainers.MsSql`, shared through an xUnit collection fixture (`[Collection("SqlServer")]`), `WebApplicationFactory<Program>` pointed at it, Respawn to reset data between tests. They cover HTTP status codes, unique index under the case-insensitive collation, restricted deletes, the filter query, the seed and the health check.
- The same project also holds the few pure tests of Infrastructure and Api helpers that need no database (seed price parser, `Error` → ProblemDetails mapping). They have no trait, never join the `SqlServer` collection, and so run without Docker.
- **Frontend** (Vitest): tree helpers, the ProblemDetails client, filter selection logic, form validation.
- Database test classes carry `[Trait("Category", "Integration")]`; `dotnet test --filter "Category!=Integration"` runs without Docker. Runner details (Microsoft.Testing.Platform, exit code 8) are in DD-04 §6.

## Alternatives considered
- xUnit assembly fixture for the container — simpler wiring, but it starts the container for any selected test in the project, so the unit filter would need Docker.
- Unit tests referencing Infrastructure and Api for the pure helper tests — keeps every pure test in one project, but breaks the "Domain + Application" boundary of the unit project (ADR-0002).
- EF Core InMemory — not relational: no unique index, no FK, no collation.
- SQLite — different engine and collation; would prove the wrong thing.
- Playwright end-to-end — valuable but expensive to set up in the timebox; listed as a future improvement.

## Consequences
- Positive: the tests prove the real behavior the reviewer cares about; each run gets an isolated database on a random port.
- Negative / accepted trade-offs: Docker is required for the integration suite and the first run pulls the SQL Server image (slow); the container needs ~2 GB of RAM.

# 0003 — Use SQL Server 2022 with EF Core 10 code-first migrations

- Status: Accepted
- Date: 2026-12-06

## Context
The brief prefers SQL Server and forbids an embedded or in-memory database for the app. The schema is two tables. Reviewers must start everything with one command.

## Decision
SQL Server 2022 (`mcr.microsoft.com/mssql/server:2022-latest`, Developer edition in a container) accessed through EF Core 10 with code-first migrations in `Infrastructure/Persistence/Migrations`. Migrations and the seed run at API startup when the environment is Development (which is what Docker Compose uses).

## Alternatives considered
- SQL Server 2025 image — GA and fine, but it adds nothing this app uses, and 2022 is the most widely exercised tag with Testcontainers. Switching is a one-line change.
- PostgreSQL — allowed, but the brief prefers SQL Server.
- Dapper + hand-written SQL scripts — more control, more code; EF Core gives migrations, constraints and LINQ for two tables at no real cost.
- Migrations as a separate init container or bundle — the right call in production, extra moving parts here.

## Consequences
- Positive: one command to run; constraints (unique, FK, CHECK) live in migrations and are tested with Testcontainers.
- Negative / accepted trade-offs: the SQL Server image is large (~1.5 GB) and slow on first pull; running migrations at startup is not safe for multi-instance production (documented in the production-readiness list).

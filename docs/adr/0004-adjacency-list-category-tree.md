# 0004 — Store the category tree as an adjacency list and validate it in memory

- Status: Accepted
- Date: 2026-12-06

## Context
Categories form a tree: one optional parent, many children, depth ≤ 10, frequent moves ("Bob's manager frequently asks him to reorganize"). We need subtree reads (storefront filter includes descendants), depth checks and cycle checks. The catalog is small: tens of categories, not millions.

## Decision
Each category stores only `ParentId` (adjacency list). Level and height are **not stored**. On every category write, the service loads all categories (one query), builds a `CategoryTree` in the domain and checks:
- **cycle**: the new parent is not the node or one of its descendants;
- **depth**: `level(newParent) + height(node) ≤ 10` (create uses `height = 1`).

For reads, the storefront tree is built in memory from the same single query; the product filter expands selected ids to their descendants in memory and runs `WHERE CategoryId IN (...)`.

## Alternatives considered
- Recursive CTE in SQL for depth/descendants — scales better, but splits the rule between SQL and C# and is harder to unit test. Easy to switch to later behind the repository.
- Materialized path (`/1/2/3/`) or closure table — fast subtree queries, but every move rewrites the whole subtree; more code and more ways to drift.
- `hierarchyid` — SQL Server specific, awkward with EF Core and with moves.
- Storing `Level` — must be updated for every descendant on each move; two sources of truth.

## Consequences
- Positive: the rules are pure, fully unit-tested C#; a move is a single-row update; schema stays trivial.
- Negative / accepted trade-offs: loading all categories per write is fine for hundreds of rows, not for hundreds of thousands. Two concurrent moves could, in theory, combine into a cycle or a depth > 10 because the check is not serialized; with a single admin this is accepted and listed under production readiness (fix: `SERIALIZABLE` transaction or `sp_getapplock` around tree writes).

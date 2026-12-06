# 0005 — Return expected failures as Result<T> and map them to ProblemDetails

- Status: Accepted
- Date: 2026-12-06

## Context
Most failures here are expected business outcomes: duplicate name, too deep, cycle, category not empty, not found. The UI needs a stable code per failure to show the right message next to the right field.

## Decision
Application services return `Result<T>` (or `Result`) carrying an `Error(Type, Code, Message)`. One small extension in the Api maps `ErrorType` to HTTP (Validation 400, NotFound 404, Conflict 409, RuleViolation 422) and writes a ProblemDetails with an extra `code`. Domain invariant violations inside entities throw `DomainException`, which services catch only where the input came from the user. Unexpected exceptions go to the global exception handler (500, no stack trace).

## Alternatives considered
- Exceptions for everything + middleware — less code at call sites, but control flow is hidden and the "expected vs unexpected" distinction is lost.
- A library (ErrorOr, FluentResults) — fine, but the needed type is ~40 lines and avoids a dependency.

## Consequences
- Positive: every failure has a documented code (see `api.md`); endpoints stay one line; tests assert codes, not messages.
- Negative / accepted trade-offs: a bit of `if (result.IsFailure)` plumbing in services.

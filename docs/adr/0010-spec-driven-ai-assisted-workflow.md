# 0010 — Build with a spec-driven, AI-assisted workflow

- Status: Accepted
- Date: 2026-12-06

## Context
AI tools are allowed and encouraged, as long as the author reviews and owns the code. The brief asks to explain how AI was used. Without written contracts, AI-generated code drifts from the rules and from previous decisions.

## Decision
Work in this order: spec (`docs/spec`) → design docs and ADRs (`docs/design`, `docs/adr`) → small task files (`docs/tasks`) → implementation with Claude Code, test first for the domain and services. Every AI-generated change is reviewed by the developer before commit. Prompts, review notes and corrected AI mistakes are logged in `docs/genai/`.

## Alternatives considered
- Free-form prompting — fast at first, inconsistent later; hard to explain in the follow-up.
- No AI — slower, and the brief encourages it.

## Consequences
- Positive: the reviewer can trace each piece of code to a criterion and a decision; AI output is constrained by written contracts.
- Negative / accepted trade-offs: ~30 minutes of the timebox go to docs up front (this planning was done before the clock started for code).

# T64 — DD-01 diagram fix

- Phase: after delivery (reported by the developer)
- Estimate: 5 min
- Depends on: T63
- Runs in parallel with: —
- Agent: main session
- Design: DD-01

## Goal
Make the move sequence diagram in DD-01 render on GitHub and in local Markdown previews.

## Changes
- Mermaid ends a statement at `;`, so the message `category.MoveTo(12, now); SaveChangesAsync()` broke the parse. It is now two messages: `MoveTo` on the entity, then `SaveChangesAsync()` on the repository.
- The success branch now also shows the service returning the result to the controller.

## Scope — files you may create or change
- `docs/design/DD-01-category-management.md`, `docs/tasks/README.md`, this file

## Tests to write first (red)
- None (documentation). No other Mermaid block in `docs/` has a `;` or `#` in a message.

## Definition of done
- [ ] The diagram renders on GitHub
- [ ] Only files inside Scope changed
- [ ] One commit `[T64] <summary>` when the developer asks; merge into `main`, push the branch and `main`

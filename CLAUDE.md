# Product Catalog — project instructions

Full-stack catalog manager for a commercial printing company (Aleyant engineering challenge): Bob manages a category tree and its products; customers browse and filter them. ASP.NET Core 10 + SQL Server + Vue 3. Timeboxed: simple, explainable code beats clever code. Every change must be easy to defend in a code review.

## Read before coding
- `docs/spec/user-stories.md` — scope and acceptance criteria AC-1 to AC-13
- `docs/design/DD-*.md` — how the feature you are touching is built
- `docs/adr/` — accepted decisions; do not contradict one without writing a new ADR
- `docs/api.md` — endpoints, shapes and error codes (the contract)
- The task file in `docs/tasks/` you were given — your exact scope
- `docs/ui-prototypes/` — interactive prototypes for the UI (open `index.html`)
- `docs/DESIGN-hp.md` — design tokens and component rules every UI change follows

## Language
Everything in the repository is written in English: code, identifiers, comments, docs, commit messages, UI text.

## Repository layout
- `backend/` — `ProductCatalog.slnx`, `Directory.Build.props`, `Directory.Packages.props`, `nuget.config`, `Dockerfile`
  - `src/`: `ProductCatalog.Domain`, `.Application`, `.Infrastructure`, `.Api`
  - `tests/`: `ProductCatalog.UnitTests` (Domain + Application), `ProductCatalog.IntegrationTests` (Testcontainers, plus pure tests of Infrastructure and Api helpers)
- `frontend/` — Vue 3 + Vite + TypeScript: `src/api`, `composables`, `components`, `views`, `styles`
- `docs/` — spec, design, adr, tasks, genai, ui-prototypes, DESIGN-hp.md, architecture.md, api.md, improvements.md
- `.github/workflows/ci.yml` — CI on GitHub Actions: backend, frontend and Docker image builds
- Root: `global.json` (SDK roll-forward, Microsoft.Testing.Platform runner), `dotnet-tools.json` (local dotnet-ef), `.gitattributes` (LF), `.editorconfig`, `docker-compose.yml`, `.env.example`, `README.md`, `DECISIONS.md`

## Commands
- Restore local tools (once): `dotnet tool restore`
- Build: `dotnet build backend/ProductCatalog.slnx`
- Unit tests: `dotnet test backend/ProductCatalog.slnx --filter "Category!=Integration"`
- All tests (Docker must be running): `dotnet test backend/ProductCatalog.slnx`
- Format: `dotnet format backend/ProductCatalog.slnx --verify-no-changes`
- New migration: `dotnet ef migrations add <Name> --project backend/src/ProductCatalog.Infrastructure --startup-project backend/src/ProductCatalog.Api --output-dir Persistence/Migrations`
- Frontend: `cd frontend && npm run dev` / `npm run test` / `npm run lint` / `npm run build`
- Full stack: `docker compose up --build` — web http://localhost:8080, API http://localhost:5080, API reference http://localhost:5080/scalar

These commands work once T00 (scaffold) is done.

## Backend rules
- Dependencies point inward: Domain depends on nothing (no NuGet packages); Application depends only on Domain; Infrastructure implements Application ports; Api is the composition root. Never reference EF Core or ASP.NET Core from Domain or Application (ADR-0002).
- Category tree rules (cycle, depth ≤ 10, level counting) live only in `CategoryTree` in the Domain. `CategoryTree.MaxDepth` is the only place the number 10 appears (ADR-0004).
- Uniqueness and referential rules are enforced twice: a service pre-check for a friendly error, and the database constraint as the real guard (unique indexes, FKs with no cascade, CHECKs). Never remove the constraint because the check exists.
- Expected failures return `Result<T>` with a typed `Error` and a code from `docs/api.md`; exceptions only for the unexpected (ADR-0005).
- Controllers (`[ApiController]`) stay thin: bind, call one service method, map the result. Never return entities; map to DTOs manually (ADR-0006).
- No MediatR, AutoMapper, FluentValidation, generic repository or `IUnitOfWork` (ADR-0006).
- Use the injected `TimeProvider`, never `DateTime.Now`/`UtcNow`. Pass `CancellationToken` end to end. Read queries use `AsNoTracking`.
- No authentication in this version (ADR-0009): do not add it unless a task says so.

## Frontend rules
- Vue 3 `<script setup lang="ts">`, Composition API. One component per file.
- UI components come from Element Plus (ADR-0007): `el-tree`, `el-tree-select`, `el-dialog`, `el-drawer`, `el-table`, `el-form`, `ElMessage`, `ElMessageBox`. Do not hand-write a component the library already has, and add no other UI kit.
- The look comes only from `src/styles/element-theme.css` (Element Plus CSS variables) and `src/styles/tokens.css` (page chrome), both from `docs/DESIGN-hp.md`. No hard-coded hex values in components. Blue (`type="primary"`) is for at most one primary action and links per view.
- No Pinia (ADR-0007). State stays in views and small composables.
- HTTP only through `src/api/http.ts`, with relative `/api` URLs. Show server error codes next to the related field when there is one.
- The client mirrors tree rules in `useCategoryTree` only to guide the user (disable invalid targets); the server is the authority.
- Touch targets ≥ 44 px; dialogs close on Esc and focus their first field.

## Tests
- Name tests `Method_Scenario_ExpectedResult` and cite the criterion they prove (`// AC-5`).
- Unit: xUnit v3, Shouldly, NSubstitute, `FakeTimeProvider`. Tree rules are tested at the 9/10/11 boundaries.
- Integration: `Testcontainers.MsSql`, `WebApplicationFactory<Program>` (`CatalogApiFactory`), Respawn. Database test classes carry `[Collection("SqlServer")]` and `[Trait("Category", "Integration")]`; pure helper tests in the same project carry neither, so they run without Docker. Never replace SQL Server with EF Core InMemory or SQLite (ADR-0008).
- Frontend: Vitest + Vue Test Utils, API mocked at the `api/` module boundary.

## Code comments
- Names and small methods say what the code does. A comment says only *why*: a non-obvious decision, a workaround or a rule reference (`// ADR-0004`, `// AC-6`), in one or two lines.
- Never: comments that restate the code, commented-out code, banners, change history, TODOs (open work goes in a task file).
- Allowed in tests: `// Arrange`, `// Act`, `// Assert` and `// AC-n`.

## Workflow
- Spec-driven: no code without a task file, no task without a design doc. If the design doc is wrong or incomplete, stop and report instead of improvising.
- Domain and services are built test first: failing test → make it pass → refactor.
- Touch only the files listed in your task's Scope.
- One commit per task in the format of "Git history", zero build warnings.
- If a task needs a file owned by another task, stop and report instead of editing it.

## Git history (shows the implementation phases)
- One branch per task, named after it: `feat/T10-domain`, `feat/T41-storefront-ui`.
- One commit per task, holding its tests and code together. Test first still applies to the work itself: write the tests, see them fail, then implement.
- Commit message: a subject `[T10] <short summary>`, a blank line, then a few short `- item` bullets. No footer, and no AI attribution or `Co-Authored-By` lines.
- Merge into `main` with `git merge --no-ff` and the message `[T10] Merge T10: <task title>`, so each task stays visible as its own branch in the history. Never squash or rebase `main`.
- When a phase ends, tag `main`: `phase-0-foundation`, `phase-1-core`, `phase-2-features`, `phase-3-verification`, `phase-4-ui`, `phase-5-delivery`. The planning commit (`[PLAN] ...`, docs only) is tagged `v0-planning`.
- Before any commit, check that `git config user.name` and `user.email` match the developer's identity; if not, stop and ask.
- When a task the developer asked for meets its Definition of done, merge it and push the task branch, `main` and any new tag to `origin` with the GitHub account pinned in the repository's local git config (`credential.https://github.com.username`). Commit, merge or push at no other time unless the developer asks, and never force-push.
- Never read or edit `.env`.
- Never install or change anything globally (no `npm install -g`, no global .NET tools); project tools stay local.
- Check package and image versions against official sources when adding them; do not rely on memory.

## Done means
Tests written first and green, zero warnings, format and lint clean, only Scope files changed, and a short report: files changed, tests added, decisions taken, open questions.

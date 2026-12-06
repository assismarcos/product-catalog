# T00 — Solution, tooling and frontend scaffold

- Phase: 0 — Foundation
- Estimate: 20 min
- Depends on: —
- Runs in parallel with: —
- Agent: main session
- Design: architecture.md (repository layout), DD-03 §4, DD-04 §5 and §6

## Goal
Create the empty, building skeleton: backend solution with four src projects and two test projects, central package versions, local tools, repository settings, and a Vite + Vue + TypeScript app. Nothing functional yet.

## Context
- ADRs: ADR-0002 (projects and references), ADR-0003 (EF Core), ADR-0007 (Vue, Element Plus), ADR-0008 (test tools)
- DD-04 §5 lists the quality gates this task must make runnable; DD-04 §6 explains the test runner settings.
- Check every package and image version against its official source before adding it (NuGet, npm, MCR).

## Scope — files you may create or change
- Repository root:
  - `global.json`: SDK `10.0.100` with `rollForward: latestMajor`, and `"test": { "runner": "Microsoft.Testing.Platform" }` (xUnit v3 4.x runs only on Microsoft.Testing.Platform)
  - `.gitattributes`: `* text=auto eol=lf` plus binary types (keeps LF even when `core.autocrlf` is on, so `dotnet format --verify-no-changes` passes)
  - `.gitignore`, `.editorconfig`, `.env.example`
  - `dotnet-tools.json` (local tool manifest) with `dotnet-ef`, same version as EF Core
- `backend/ProductCatalog.slnx`, `Directory.Build.props` (net10.0, LangVersion latest, Nullable, ImplicitUsings, TreatWarningsAsErrors), `Directory.Packages.props`, `nuget.config`
- `backend/src/*/*.csproj` with the project references of ADR-0002 and the package references each project needs:
  - Infrastructure: `Microsoft.EntityFrameworkCore.SqlServer`
  - Api: `Microsoft.AspNetCore.OpenApi`, `Scalar.AspNetCore`, `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Design` (private assets)
- `backend/src/ProductCatalog.Api/Program.cs`: minimal host plus `public partial class Program;` (T12 writes the real one)
- `backend/tests/*/*.csproj`: xunit.v3, Shouldly, NSubstitute and `Microsoft.Extensions.TimeProvider.Testing` (unit); xunit.v3, Shouldly, `Microsoft.Extensions.TimeProvider.Testing`, `Testcontainers.MsSql`, Respawn and `Microsoft.AspNetCore.Mvc.Testing` (integration). Both set `<TestingPlatformCommandLineArguments>--ignore-exit-code 8</TestingPlatformCommandLineArguments>` (DD-04 §6).
- `frontend/` from `npm create vue@latest` (TypeScript, Router, Vitest, ESLint), cleaned of demo components and assets:
  - dependencies `element-plus`, `@element-plus/icons-vue`; dev dependencies `unplugin-vue-components`, `unplugin-auto-import`
  - `vite.config.ts`: both plugins with `ElementPlusResolver({ importStyle: false })` (styles load once from `main.ts`, DD-03 §4) and `dts` files under `src/`
  - `package.json` script `"test": "vitest run --passWithNoTests"`
  - placeholder `App.vue` (`<RouterView />`), `views/StorefrontView.vue` (a heading only), `router/index.ts` with the `/` route, `index.html` title and `lang="en"`

## Out of scope
- Any domain, application, persistence or UI code (later tasks)
- Placeholder tests: there are none; the first tests arrive in T01

## Tests to write first (red)
- None. The checks are the gates: `dotnet build backend/ProductCatalog.slnx` with zero warnings; `dotnet test backend/ProductCatalog.slnx` exits 0 with no tests; `npm run build`, `npm run lint` and `npm run test` succeed.

## Definition of done
- [ ] Gates above pass; `dotnet format backend/ProductCatalog.slnx --verify-no-changes` clean
- [ ] `dotnet tool restore` installs `dotnet-ef` locally (nothing installed globally)
- [ ] Only files inside Scope changed
- [ ] One commit `[T00] <summary>` (tests and code together); merge into `main`, push the branch and `main`; tag `phase-0-foundation` after T01, pushed
- [ ] Short report: files changed, versions chosen, decisions taken, open questions

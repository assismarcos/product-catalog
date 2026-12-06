# 03 — Review log

AI mistakes caught during implementation, how they were caught and how they were fixed. Each one was found by a test, a build gate or a diff review before the task was merged.

| Task | What the AI did | Caught by | Fix |
| --- | --- | --- | --- |
| Planning | Several task files and design docs were inconsistent with each other (contracts, timebox, parallel pairs, git flow). | Review of the docs before implementation | Rewrote the affected tasks and DD-01/DD-02 with full contracts before any code. |
| T01 / T11 | The naming rules in `.editorconfig` flagged PascalCase private constants and `static readonly` fields, against the .NET convention. | `dotnet format --verify-no-changes` | Added explicit PascalCase rules for private constants and `static readonly` fields. |
| T11 | The EF Core migration (generated code) failed the style analyzers. | Build with warnings as errors | `Migrations/.editorconfig` marks the folder as `generated_code`. |
| T11 | The product list query sorted after projecting to a record, which EF Core cannot translate to SQL. | Integration test against SQL Server | Sort on the entity columns first, then project. |
| T12 | A test for startup seeding was written after the code, so it had never been seen failing. | Review against the test-first rule | Ran it once with seeding turned off to prove it fails, then restored it. |
| T12 | Validation errors were promised in JSON names (`name`), but request records bind through constructors and the keys came out as C# names (`Name`). The metadata provider added for this had no effect. | T30 integration test `PostCategory_WithBlankName_Returns400WithValidationCode` | `ValidationProblemResponse` converts the keys to camelCase; the ineffective provider was removed. |
| T21 | A first draft of failure-path tests used `result.Error?.Code.ShouldBe(...)`, which passes silently when there is no error. | Self-review before commit | `result.Error.ShouldNotBeNull().Code.ShouldBe(...)`. |
| T21 | `[FromQuery] int[]? categoryIds` binds a missing parameter to an empty array, which would have returned no products instead of all of them. | Reading the binding rules against `api.md` | The controller passes `null` for an empty array; covered by `GetProducts_WithoutFilter_ReturnsAllSeededProducts`. |
| T41 | The first 360 px screenshot was taken before the mobile viewport settled and looked like horizontal overflow, while the report said there was none. | Reviewing the screenshots against the report | Compared with the later 360 px captures, which fit the screen; only those are used. |
| T42 | Element Plus form rules never ran under Vitest (the validator import resolved to a module object), so form tests could pass without validating anything. | The price rule test, written first, would not fail for the right reason | Vitest inlines `element-plus`; noted in the task with the developer's OK. |
| T42 | A commit bullet attributed the code auto-fill to the move dialog instead of the product form. | Reading the commit before pushing | Message corrected before the branch was pushed. |
| T50 | Swapped the web image for an unprivileged nginx variant on another port, which the design doc does not describe. | Diff review against DD-04 §2 | Back to `nginx:alpine` on port 80, as designed; the DoD allows root where the image needs it. |
| T30 | The merge commit used a shortened task title ("API integration tests" instead of "API integration tests with Testcontainers"). | Final review against the task files | Left as is: `main` is never rewritten. Later merges were checked against the task title first. |
| T52 | No test cited AC-12 (usable from 360 px to desktop). | Final review of the AC citations | The mobile full-screen details test now cites AC-12 with AC-11. |
| Tooling | A shell command embedded JavaScript template literals inside double quotes, so the shell ran parts of it as commands. | Reading the command output | Checked the reflog that nothing was merged or committed; file edits moved to the editor tool and quoted heredocs. |

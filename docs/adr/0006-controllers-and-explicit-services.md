# 0006 — Use API controllers and explicit services; no MediatR, AutoMapper or FluentValidation

- Status: Accepted
- Date: 2026-12-06

## Context
There are 12 endpoints and two application services. The API must be easy to read and explain in review. ASP.NET Core controllers with `[ApiController]` give attribute routing, automatic DataAnnotations validation (400 `ValidationProblemDetails`), OpenAPI metadata and per-action authorization out of the box. MediatR and AutoMapper moved to commercial licenses in 2025 and add indirection.

## Decision
- Two controllers: `CategoriesController` (`/api/categories`) and `ProductsController` (`/api/products`), each with the storefront reads and the admin writes for its resource.
- `[ApiController]` model validation with DataAnnotations on request records handles input shape. Business rules live in Domain/Application.
- Controllers call `CategoryService` / `ProductService` directly (concrete classes, no interfaces; unit tests substitute the repositories instead) and map `Result<T>` to an `IActionResult` through shared helpers in `Api/Http` (`this.ToActionResult(result)`, `this.ToCreatedResult(...)`). Mapping to DTOs is manual: the services build `CategoryResponse`, `CategoryNode` and `ProductDetail`, and the repository query projects `ProductSummary`.
- `DbContext` is the unit of work: one `SaveChangesAsync` per use case.

## Alternatives considered
- Minimal APIs — less ceremony for 12 endpoints, but controllers are more familiar to the developer and to most reviewers, and offer the same features here.
- MediatR + pipeline behaviors — useful with many cross-cutting concerns; here it hides a two-step flow behind a dispatcher and adds a license question.
- AutoMapper / Mapster — saves little for ~6 DTOs and moves errors to runtime.
- FluentValidation — nicer rules, but the field rules are simple enough for DataAnnotations and one package fewer.

## Consequences
- Positive: a reviewer follows `CategoriesController.Create` → `CategoryService.CreateAsync` → `CategoryTree` → repository without tooling; few packages; no license risk; admin actions can later get `[Authorize(Policy = "Admin")]` one by one.
- Negative / accepted trade-offs: a little more boilerplate than Minimal APIs; cross-field rules (`priceMax ≥ priceMin`) are checked in the domain rather than declaratively.

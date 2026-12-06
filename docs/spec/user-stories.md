# Product Catalog — User stories and acceptance criteria

- Status: Approved
- Date: 2026-12-06
- Source: *Aleyant – Full Stack Engineering Challenge* (PDF), suggested timebox 3–4 hours

This is the **spec** step of Spec-Driven Development. It says what we build and why. How each feature is built lives in `docs/design/`; the decisions behind it live in `docs/adr/`.

## User stories

> **US-1 (Admin)** — **As** Bob, the catalog manager, **I want to** create, rename, move and delete categories, **so that** I can reorganize the catalog whenever print lines or promotions change.

> **US-2 (Admin)** — **As** Bob, **I want to** create, edit, delete and move products between categories, **so that** the catalog always shows what we sell.

> **US-3 (Storefront)** — **As** a customer, **I want to** browse the live category tree, filter products by one or more categories and open a product's full details, **so that** I can find the print product I need on any device.

## Acceptance criteria

Each criterion has at least one automated test with the same business-language name. Design docs, task files and tests refer to criteria by ID.

| ID | Criterion |
| --- | --- |
| AC-1 | I can create a category at the top level or under an existing category. |
| AC-2 | Category names are unique across the whole catalog, case-insensitive; a duplicate is rejected (409 Conflict). |
| AC-3 | I can rename a category; the uniqueness rule (AC-2) applies. |
| AC-4 | I can move a category (with its whole subtree) under another category or to the top level. Moving it under itself or one of its descendants is rejected (400). |
| AC-5 | The hierarchy never exceeds 10 levels. A create or move that would make any node deeper than level 10 is rejected (422). |
| AC-6 | I can delete a category only when it has no subcategories and no products; otherwise the delete is rejected (409) and nothing is removed. |
| AC-7 | I can create, edit and delete a product with name, code, description, price range, image URL and one category. |
| AC-8 | I can move a product to another category. |
| AC-9 | The storefront shows the current category tree (data comes from the database on each load, never hard-coded). |
| AC-10 | Selecting one or more categories shows the products of every selected category **and their descendants** (union). With nothing selected, all products are shown. |
| AC-11 | Clicking a product opens its full details (image, name, category path, price range, description) in a side panel (desktop) or a full-screen sheet (mobile). |
| AC-12 | The storefront and the admin are usable from 360 px phones to desktop screens. |
| AC-13 | The database is seeded with the sample JSON on first start. |

## Business rules and clarifications

These make the criteria precise enough to test. Each one is an assumption recorded in `DECISIONS.md`.

| Rule | Criterion |
| --- | --- |
| Name is required, trimmed, 1–100 characters. Uniqueness compares the trimmed name ignoring case (`Business` = `business`). | AC-1, AC-2, AC-3 |
| A category has at most one parent (`ParentId` null = top level). Several top-level categories are allowed. | AC-1, AC-4 |
| A top-level category is **level 1**. "Print Products" from the sample JSON is a normal top-level category. | AC-5 |
| Create under parent P is allowed when `level(P) + 1 ≤ 10`. Move of node N under P is allowed when `level(P) + height(N) ≤ 10`, where `height(N)` counts N and its deepest descendant chain. | AC-5 |
| Deleting never cascades: Bob moves or deletes the children first. | AC-6 |
| A product belongs to exactly one category, which can be any category (leaf or not). | AC-7, AC-8 |
| Product code (`slug`) is required, unique, lowercase letters, digits and hyphens, up to 100 characters. It comes from the sample JSON `id`. | AC-7 |
| Product name 1–150 characters; description up to 2000; image URL optional, absolute http(s), up to 500. | AC-7 |
| Price range is stored as two numbers, `priceMin ≤ priceMax`, both ≥ 0, in USD. The text "$15 - $100" is only a display format. | AC-7, AC-13 |
| Siblings are listed alphabetically. There is no manual ordering. | AC-9 |
| "Live" means the tree is read from the API on page load and when the browser tab regains focus. There is no push update. | AC-9 |
| Admin and storefront are two routes of the same SPA (`/` and `/admin`). There is no login (see DECISIONS.md and the improvements doc). | AC-1 to AC-8 |

## Out of scope

Authentication and roles, ordering/cart/checkout, image upload, drag-and-drop reordering, manual sibling order, pagination, multi-language, audit history, soft delete. They are listed with reasons in [improvements.md](../improvements.md).

## Where each criterion is designed and tested

| Criterion | Design docs | Tasks |
| --- | --- | --- |
| AC-1 to AC-6 | DD-01 | T10, T11, T20, T30 |
| AC-7, AC-8 | DD-02 | T10, T11, T21, T30 |
| AC-9 to AC-11 | DD-02, DD-03 | T21, T30, T40, T41 |
| AC-12 | DD-03 | T40, T41, T42 |
| AC-13 | DD-04 | T11, T30, T50 |

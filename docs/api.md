# API

Base path `/api`. JSON with camelCase. Errors are RFC 9457 ProblemDetails with an extra `code` field. The live reference is served by Scalar at `/scalar` (Development).

There is no authentication in this version (see [improvements.md](improvements.md)). Writes (POST/PUT/DELETE) are the admin actions and reads (GET) are the storefront, so an `[Authorize(Policy = "Admin")]` attribute can be added to the write actions later without changing routes.

## Storefront (read)

| Method | Path | Description | Responses |
| --- | --- | --- | --- |
| GET | `/api/categories/tree` | Full tree, siblings ordered by name. Each node has `productCount` (own) and `totalProductCount` (own + descendants). | 200 |
| GET | `/api/products?categoryIds=3&categoryIds=4&search=card` | Products in **any** selected category or its descendants (AC-10), optional name search, ordered by name. No `categoryIds` = all products. Ids that no longer exist are ignored (a category deleted while the storefront was open must not break the page); if none of the ids exist, the list is empty. | 200 |
| GET | `/api/products/{id}` | Full details with the category path (breadcrumb). | 200, 404 |

### Shapes

```jsonc
// GET /api/categories/tree
[
  {
    "id": 1, "name": "Print Products", "parentId": null, "level": 1,
    "productCount": 0, "totalProductCount": 80,
    "children": [ { "id": 2, "name": "Business", "parentId": 1, "level": 2, "productCount": 0, "totalProductCount": 40, "children": [ /* ... */ ] } ]
  }
]

// GET /api/products  (summary)
[ { "id": 1, "slug": "business-cards", "name": "Business Cards", "priceMin": 15.00, "priceMax": 100.00,
    "imageUrl": "https://placehold.co/600x400/png?text=Business+Cards", "categoryId": 3, "categoryName": "Business Essentials" } ]

// GET /api/products/1  (detail)
{ "id": 1, "slug": "business-cards", "name": "Business Cards", "description": "Business cards in matte, gloss, or soft-touch finish.",
  "priceMin": 15.00, "priceMax": 100.00, "imageUrl": "https://placehold.co/600x400/png?text=Business+Cards",
  "categoryId": 3,
  "categoryPath": [ { "id": 1, "name": "Print Products" }, { "id": 2, "name": "Business" }, { "id": 3, "name": "Business Essentials" } ],
  "createdAt": "2026-12-06T15:00:00Z", "updatedAt": "2026-12-06T15:00:00Z" }
```

## Admin — categories

| Method | Path | Body | Responses |
| --- | --- | --- | --- |
| GET | `/api/categories/{id}` | — (one category; the target of the `Location` header after a create) | 200, 404 |
| POST | `/api/categories` | `{ "name": "Signage", "parentId": 1 }` (`parentId` null = top level) | 201 + `Location: /api/categories/{id}`, 400, 404 (parent), 409 `category.name_taken`, 422 `category.max_depth_exceeded` |
| PUT | `/api/categories/{id}` | `{ "name": "Business & Office" }` (rename) | 200, 400, 404, 409 `category.name_taken` |
| PUT | `/api/categories/{id}/parent` | `{ "parentId": 5 }` (move; null = top level) | 200, 400 `category.cycle`, 404, 422 `category.max_depth_exceeded` |
| DELETE | `/api/categories/{id}` | — | 204, 404, 409 `category.not_empty` |

Move is a separate endpoint from rename because it has different rules and errors, and it maps 1:1 to the "Move to…" dialog.

```jsonc
// CategoryResponse (GET by id, POST, PUT)
{ "id": 8, "name": "Signage", "parentId": 1, "level": 2 }
```

## Admin — products

| Method | Path | Body | Responses |
| --- | --- | --- | --- |
| POST | `/api/products` | `ProductRequest` | 201 + `Location: /api/products/{id}` + product detail, 400, 404 (category), 409 `product.slug_taken` |
| PUT | `/api/products/{id}` | `ProductRequest` (full replace, can also change category) | 200 + product detail, 400, 404, 409 `product.slug_taken` |
| PUT | `/api/products/{id}/category` | `{ "categoryId": 4 }` (move) | 200 + product detail, 400, 404 (product or category) |
| DELETE | `/api/products/{id}` | — | 204, 404 |

```jsonc
// ProductRequest
{ "slug": "door-hangers", "name": "Door Hangers", "description": "Die-cut hangers for local campaigns.",
  "priceMin": 35.00, "priceMax": 220.00, "imageUrl": "https://placehold.co/600x400/png?text=Door+Hangers", "categoryId": 4 }
```

## Error catalog

| Code | HTTP | When |
| --- | --- | --- |
| `validation` | 400 | Request fails DataAnnotations (with `errors` by field; the automatic `[ApiController]` 400 is customized in `Program.cs` to carry `code`), or a domain invariant fails (`detail` says which) |
| `category.not_found` / `product.not_found` | 404 | Id does not exist (also for a missing parent or target category) |
| `category.name_taken` | 409 | Another category has the same name, ignoring case (AC-2) |
| `category.cycle` | 400 | Move target is the category itself or one of its descendants (AC-4) |
| `category.max_depth_exceeded` | 422 | Create or move would put a node below level 10 (AC-5). `detail` says the resulting depth. |
| `category.not_empty` | 409 | Delete of a category with subcategories or products (AC-6). `detail` gives both counts. |
| `product.slug_taken` | 409 | Another product uses the code |
| `unexpected` | 500 | Unhandled exception (logged with trace id) |

```json
{
  "type": "https://httpstatuses.io/422",
  "title": "Category hierarchy too deep",
  "status": 422,
  "detail": "Moving 'Business' under 'Level 9' would place 'Business Essentials' at level 11; the maximum is 10.",
  "code": "category.max_depth_exceeded",
  "traceId": "00-…"
}
```

## Operational

| Method | Path | Description |
| --- | --- | --- |
| GET | `/health` | Liveness + database check (used by Docker health checks) |
| GET | `/openapi/v1.json`, `/scalar` | OpenAPI document and UI (Development only) |

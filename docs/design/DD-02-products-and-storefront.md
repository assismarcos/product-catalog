# DD-02 — Products and storefront queries

- Status: Approved
- Spec: docs/spec/user-stories.md (AC-7, AC-8, AC-10, AC-11)
- Related ADRs: ADR-0003, ADR-0004, ADR-0005, ADR-0006

## 1. Goal and scope
Bob manages products (create, edit, delete, move). Customers filter products by several categories (descendants included) and open a product's details. The category tree the storefront shows is read through `CategoryService` ([DD-01](DD-01-category-management.md) §2).

Out of scope: prices per quantity/finish, variants, stock, images upload, cart, pagination, full-text search.

## 2. Proposed solution

**Write side** — `ProductService` checks that the category exists, builds or updates the `Product` entity (invariants in the domain) and saves. A friendly pre-check reports a taken slug; the unique index is the real guard.

**Read side** — no separate read model.

1. `GET /api/products?categoryIds=..&search=..`: the service loads all categories once, drops ids that no longer exist, expands the rest to `selected ∪ descendants` with `CategoryTree`, then the repository runs one query `WHERE CategoryId IN (@ids) [AND Name LIKE @search]` ordered by name, projected to `ProductSummary` (`AsNoTracking`). No `categoryIds` means every product; ids given but none left means an empty list.
2. `GET /api/products/{id}`: the product plus its category path (`CategoryTree.Path`), mapped to `ProductDetail`.

```mermaid
flowchart LR
  sel["selected: Business (2), Specialty (7)"] --> expand["expand with CategoryTree<br/>{2,3,4,7}"]
  expand --> q["SELECT ... FROM Products<br/>WHERE CategoryId IN (2,3,4,7)"]
```

## 3. Contracts

### Domain
```csharp
public sealed record ProductDetails(string Slug, string Name, string? Description,
    decimal PriceMin, decimal PriceMax, string? ImageUrl);   // the editable fields, grouped

public sealed class Product
{
    public const int SlugMaxLength = 100, NameMaxLength = 150, DescriptionMaxLength = 2000, ImageUrlMaxLength = 500;
    public int Id { get; }  public string Slug { get; }  public string Name { get; }  public string? Description { get; }
    public decimal PriceMin { get; }  public decimal PriceMax { get; }  public string? ImageUrl { get; }
    public int CategoryId { get; }  public DateTimeOffset CreatedAt { get; }  public DateTimeOffset UpdatedAt { get; }
    public static Product Create(ProductDetails details, int categoryId, DateTimeOffset now);
    public void Update(ProductDetails details, int categoryId, DateTimeOffset now);
    public void MoveTo(int categoryId, DateTimeOffset now);
}
```

### Records (Application)
```csharp
public sealed record ProductRequest(
    [Required, StringLength(100), RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$")] string Slug,
    [Required, StringLength(150)] string Name,
    [StringLength(2000)] string? Description,
    [Range(0, 999_999.99)] decimal PriceMin,
    [Range(0, 999_999.99)] decimal PriceMax,
    [Url, StringLength(500)] string? ImageUrl,
    int CategoryId);
public sealed record MoveProductRequest(int CategoryId);

public sealed record CategoryRef(int Id, string Name);
public sealed record ProductSummary(int Id, string Slug, string Name, decimal PriceMin, decimal PriceMax, string? ImageUrl,
    int CategoryId, string CategoryName);
public sealed record ProductDetail(int Id, string Slug, string Name, string? Description, decimal PriceMin, decimal PriceMax,
    string? ImageUrl, int CategoryId, IReadOnlyList<CategoryRef> CategoryPath, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
```
`CategoryPath` runs from the top-level category down to the product's own category. Mapping is manual (`ProductDetail` is built in the service; `ProductSummary` is projected by the repository query).

### Errors
`ProductErrors` builds `NotFound(id)` (`product.not_found`) and `SlugTaken(slug)` (`product.slug_taken`). A missing category uses `CategoryErrors.NotFound` (`category.not_found`).

### Port
```csharp
public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id, CancellationToken ct);   // tracked; one row, also used by the detail read
    Task<IReadOnlyList<ProductSummary>> ListAsync(IReadOnlyCollection<int>? categoryIds, string? search,
        CancellationToken ct);                                    // AsNoTracking; null = all, empty = none; ordered by name
    Task<bool> SlugExistsAsync(string slug, int? exceptId, CancellationToken ct);
    void Add(Product product);
    void Remove(Product product);
    Task<Result> SaveChangesAsync(CancellationToken ct);         // unique 2601/2627 => product.slug_taken
}
```

### Service
```csharp
public sealed class ProductService(IProductRepository products, ICategoryRepository categories, TimeProvider clock)
{
    Task<IReadOnlyList<ProductSummary>> ListAsync(IReadOnlyCollection<int>? categoryIds, string? search, CancellationToken ct);
    Task<Result<ProductDetail>> GetAsync(int id, CancellationToken ct);
    Task<Result<ProductDetail>> CreateAsync(ProductRequest request, CancellationToken ct);
    Task<Result<ProductDetail>> UpdateAsync(int id, ProductRequest request, CancellationToken ct);
    Task<Result<ProductDetail>> MoveAsync(int id, MoveProductRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(int id, CancellationToken ct);
}
```
`ICategoryRepository.GetAllAsync` gives the tree for the filter expansion, the existence check and the category path.

Endpoints and error codes: [api.md](../api.md).

## 4. Data model

```sql
CREATE TABLE dbo.Products (
    Id          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    Slug        nvarchar(100)  NOT NULL,
    Name        nvarchar(150)  NOT NULL,
    Description nvarchar(2000) NULL,
    PriceMin    decimal(10,2)  NOT NULL,
    PriceMax    decimal(10,2)  NOT NULL,
    ImageUrl    nvarchar(500)  NULL,
    CategoryId  int NOT NULL CONSTRAINT FK_Products_Category REFERENCES dbo.Categories(Id), -- NO ACTION
    CreatedAt   datetime2(0)   NOT NULL,
    UpdatedAt   datetime2(0)   NOT NULL,
    CONSTRAINT CK_Products_Price CHECK (PriceMin >= 0 AND PriceMax >= PriceMin)
);
CREATE UNIQUE INDEX UX_Products_Slug ON dbo.Products(Slug);
CREATE INDEX IX_Products_CategoryId ON dbo.Products(CategoryId) INCLUDE (Name);
```

Why two decimals instead of the JSON text `"$15 - $100"`: it can be validated, sorted and filtered (future price filter), and formatting is a UI concern. Timestamps follow DD-01 §4 (UTC `DateTimeOffset` stored as `datetime2(0)`).

## 5. Business rules and validation

| Rule | Where | Error |
| --- | --- | --- |
| Field shapes (lengths, slug pattern, URL, ranges) | DataAnnotations on `ProductRequest` | 400 `validation` |
| Name/slug not blank after trim; `PriceMin ≥ 0`; `PriceMax ≥ PriceMin`; image URL, when given, absolute `http` or `https` | `Product.Create` / `Product.Update` (`DomainException`, caught by the service) + CHECK constraint for prices | 400 `validation` |
| Slug unique | Service pre-check `SlugExistsAsync` for a friendly message; **unique index** is the real guard | 409 `product.slug_taken` |
| Category exists (create, update, move) | Service, with `CategoryTree.Contains` | 404 `category.not_found` |
| Product exists | Service | 404 `product.not_found` |
| Filter is a union and includes descendants | `ProductService.ListAsync` with `CategoryTree.Descendants` | — |
| Unknown id in `categoryIds` (for example, deleted by the admin while the storefront is open) | Service ignores it; if no id is left, the result is empty, not the full catalog | 200 |
| `search` trimmed, max 100 chars, `LIKE '%term%'` (parameterized) | Service / repository | — |

`[Url]` also accepts `ftp:`; the domain rule narrows it to `http`/`https` as the spec says.

## 6. Testing approach

Unit, Domain (`UnitTests/Domain/ProductTests.cs`):
- `Create_WhenPriceMaxLowerThanMin_ThrowsDomainException`, `Create_WithNonHttpImageUrl_ThrowsDomainException` (AC-7)
- `MoveTo_ChangesCategoryAndUpdatedAt` (AC-8)

Unit, Application (`UnitTests/Application/Products/ProductServiceTests.cs`):
- `ListAsync_WithParentSelected_IncludesDescendantCategories` (AC-10)
- `ListAsync_WithTwoCategories_ReturnsUnion` (AC-10)
- `ListAsync_WithUnknownCategoryId_IgnoresIt`, `ListAsync_WithOnlyUnknownCategoryIds_ReturnsEmpty` (AC-10)
- `CreateAsync_WithMissingCategory_ReturnsNotFound`, `CreateAsync_WithTakenSlug_ReturnsSlugTaken`, `CreateAsync_WhenPriceMaxLowerThanMin_ReturnsValidation` (AC-7)
- `GetAsync_ReturnsCategoryPathFromRoot` (AC-11)
- `MoveAsync_ToMissingCategory_ReturnsNotFound` (AC-8)

Integration, persistence (`IntegrationTests/Persistence/`):
- `ProductSaveChanges_WhenSlugTaken_ReturnsSlugTaken` (AC-7)
- `ListAsync_FiltersByCategoryIdsAndSearch_OrderedByName`, `ListAsync_WithEmptyCategoryIds_ReturnsNothing` (AC-10)

Integration, HTTP (`IntegrationTests/Api/ProductsApiTests.cs`):
- `GetProducts_WithBusinessAndSpecialty_ReturnsFourteenSeededProducts` (AC-10, uses the seed)
- `GetProducts_WithoutFilter_ReturnsAllSeededProducts` (AC-10)
- `GetProduct_ReturnsCategoryPath` (AC-11)
- `PostProduct_DuplicateSlug_Returns409` (AC-7)
- `PutProductCategory_MovesProduct` (AC-8)

## 7. Risks and open questions
- Should a filter on several categories be AND? For a single-category product model AND would almost always be empty, so **OR** is the only useful reading.
- Products in non-leaf categories are allowed; the storefront shows them when the parent (or an ancestor) is selected.
- No pagination: fine for dozens of products. Add `page/pageSize` when the catalog grows.

## 8. Task breakdown
T01 — Contracts, T10 — Domain, T11 — Persistence and seed, T21 — Product service and endpoints, T30 — API integration tests, T41 — Storefront UI, T42 — Admin UI.

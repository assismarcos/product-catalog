# DD-01 — Category management

- Status: Approved
- Spec: docs/spec/user-stories.md (AC-1 to AC-6, AC-9)
- Related ADRs: ADR-0002, ADR-0003, ADR-0004, ADR-0005, ADR-0006

## 1. Goal and scope
Bob can create, rename, move and delete categories while the system guarantees: unique names (case-insensitive), at most one parent, no cycles, depth ≤ 10, and no accidental cascade deletes. The storefront reads the same categories as a tree with product counts.

Out of scope: manual sibling ordering, drag-and-drop, bulk moves, soft delete, history.

## 2. Proposed solution

```mermaid
sequenceDiagram
  participant UI as Admin (Move dialog)
  participant E as CategoriesController
  participant S as CategoryService
  participant R as ICategoryRepository
  participant T as CategoryTree (Domain)
  UI->>E: PUT /api/categories/7/parent { parentId: 12 }
  E->>S: MoveAsync(7, request)
  S->>R: GetAllAsync()  (one query, all categories)
  S->>T: CategoryTree.From(all).CanMove(7, 12)
  alt TreeCheck.Cycle or TreeCheck.MaxDepthExceeded
    T-->>S: TreeCheck
    S-->>E: Result failure (category.cycle / category.max_depth_exceeded)
    E-->>UI: 400 / 422 ProblemDetails
  else TreeCheck.Ok
    S->>R: GetByIdAsync(7)  (tracked)
    S->>S: category.MoveTo(12, now)
    S->>R: SaveChangesAsync()
    S-->>E: Result success (CategoryResponse)
    E-->>UI: 200 CategoryResponse
  end
```

The Move dialog in the UI already disables invalid targets using the same rules on the client (from `GET /api/categories/tree`), so the server error is a safety net, not the main UX.

**Tree read** — `GET /api/categories/tree` is served by `CategoryService.GetTreeAsync`: one query for all categories, one grouped count of products per category (`GROUP BY CategoryId`), then the nodes, `level` and `totalProductCount` are built in memory with `CategoryTree`. Siblings are ordered by name.

## 3. Contracts

### Endpoints
See [api.md](../api.md#admin--categories) (and the storefront table for the tree): `GET /api/categories/tree`, `GET /api/categories/{id}`, `POST /api/categories`, `PUT /api/categories/{id}`, `PUT /api/categories/{id}/parent`, `DELETE /api/categories/{id}`.

### Domain
```csharp
public sealed class Category
{
    public const int NameMaxLength = 100;
    public int Id { get; }  public string Name { get; }  public int? ParentId { get; }
    public DateTimeOffset CreatedAt { get; }  public DateTimeOffset UpdatedAt { get; }
    public static Category Create(string name, int? parentId, DateTimeOffset now); // trims; blank or too long => DomainException
    public void Rename(string name, DateTimeOffset now);
    public void MoveTo(int? parentId, DateTimeOffset now);   // tree rules are checked by CategoryTree before
}

public enum TreeCheck { Ok, Cycle, MaxDepthExceeded }

public sealed class CategoryTree   // immutable, built from (Id, ParentId) pairs
{
    public const int MaxDepth = 10;
    public static CategoryTree From(IEnumerable<(int Id, int? ParentId)> nodes);
    public static CategoryTree From(IEnumerable<Category> categories);
    public bool Contains(int id);
    public IReadOnlyList<int> Children(int? parentId);      // null = top-level categories
    public int Level(int id);                                // top level = 1
    public int Height(int id);                               // a leaf = 1
    public IReadOnlyList<int> Descendants(int id);           // whole subtree, without id
    public bool IsDescendant(int id, int of);
    public IReadOnlyList<int> Path(int id);                  // ids from the top-level ancestor down to id
    public TreeCheck CanAddChild(int? parentId);
    public TreeCheck CanMove(int id, int? newParentId);
}
```
The Domain cannot return the Application `Error`, so the tree answers with `TreeCheck` and the service turns it into the error code.

### Records (Application)
```csharp
public sealed record CreateCategoryRequest([Required, StringLength(100)] string Name, int? ParentId);
public sealed record RenameCategoryRequest([Required, StringLength(100)] string Name);
public sealed record MoveCategoryRequest(int? ParentId);
public sealed record CategoryResponse(int Id, string Name, int? ParentId, int Level);
public sealed record CategoryNode(int Id, string Name, int? ParentId, int Level, int ProductCount, int TotalProductCount,
    IReadOnlyList<CategoryNode> Children);
```

### Errors
`CategoryErrors` builds every category error with its code from [api.md](../api.md#error-catalog): `NotFound(id)`, `NameTaken(name)`, `Cycle()`, `MaxDepthExceeded(detail)`, `NotEmpty(childCount, productCount)`.

### Port
```csharp
public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct);                       // AsNoTracking
    Task<Category?> GetByIdAsync(int id, CancellationToken ct);                             // tracked, for writes
    Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken ct);           // trimmed, CI collation
    Task<IReadOnlyDictionary<int, int>> CountProductsByCategoryAsync(CancellationToken ct); // own products per category
    void Add(Category category);
    void Remove(Category category);
    Task<Result> SaveChangesAsync(CancellationToken ct); // unique 2601/2627 => category.name_taken; FK 547 => category.not_empty
}
```
`CountProductsByCategoryAsync` serves both the tree counts and the delete check, so `CategoryService` needs no product repository.

### Service
```csharp
public sealed class CategoryService(ICategoryRepository repository, TimeProvider clock)
{
    Task<IReadOnlyList<CategoryNode>> GetTreeAsync(CancellationToken ct);
    Task<Result<CategoryResponse>> GetAsync(int id, CancellationToken ct);
    Task<Result<CategoryResponse>> CreateAsync(CreateCategoryRequest request, CancellationToken ct);
    Task<Result<CategoryResponse>> RenameAsync(int id, RenameCategoryRequest request, CancellationToken ct);
    Task<Result<CategoryResponse>> MoveAsync(int id, MoveCategoryRequest request, CancellationToken ct);
    Task<Result> DeleteAsync(int id, CancellationToken ct);
}
```
No interface: the controller depends on the class (ADR-0006), and unit tests substitute the repository.

## 4. Data model

```sql
CREATE TABLE dbo.Categories (
    Id         int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
    Name       nvarchar(100) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,  -- explicit CI collation => case-insensitive unique
    ParentId   int               NULL CONSTRAINT FK_Categories_Parent REFERENCES dbo.Categories(Id), -- NO ACTION
    CreatedAt  datetime2(0)      NOT NULL,
    UpdatedAt  datetime2(0)      NOT NULL,
    CONSTRAINT CK_Categories_NotOwnParent CHECK (ParentId IS NULL OR ParentId <> Id)
);
CREATE UNIQUE INDEX UX_Categories_Name ON dbo.Categories(Name);
CREATE INDEX IX_Categories_ParentId ON dbo.Categories(ParentId);
```
(Generated by the EF Core migration; shown here for review.) The collation is set on the column, so the rule does not depend on the server default. Timestamps are `DateTimeOffset` (UTC) in C# and `datetime2(0)` in SQL through a value converter.

## 5. Business rules and validation

| Rule | Where | Error |
| --- | --- | --- |
| Name required, trimmed, ≤ 100 | DataAnnotations (shape) + `Category.Create` / `Rename` (trim, not blank; `DomainException` caught by the service) | 400 `validation` |
| Name unique ignoring case | Service pre-check `NameExistsAsync` for a friendly message; **unique index** is the real guard (race-safe) | 409 `category.name_taken` |
| At most one parent | Schema (`ParentId` single column) | — |
| Not its own parent / descendant | `CategoryTree.CanMove` returns `Cycle` (+ CHECK constraint for the trivial case) | 400 `category.cycle` |
| Depth ≤ 10 on create | `CategoryTree.CanAddChild(parentId)`: `level(parent) + 1 ≤ 10` | 422 `category.max_depth_exceeded` |
| Depth ≤ 10 on move | `CategoryTree.CanMove(id, newParentId)`: `level(newParent) + height(id) ≤ 10` (top level: `height(id) ≤ 10`) | 422 `category.max_depth_exceeded` (`detail` gives the resulting depth) |
| Parent / target / category exists | Service, with `CategoryTree.Contains` | 404 `category.not_found` |
| Delete only when empty | Service counts children (`CategoryTree.Children`) and products (`CountProductsByCategoryAsync`) and returns both in `detail`; **FK NO ACTION** is the real guard (a race ends as 409 without counts) | 409 `category.not_empty` |
| Moving to the current parent | No-op, returns 200 without saving | — |

`CategoryTree` is the only place that knows the number 10 (`CategoryTree.MaxDepth`).

## 6. Testing approach

Unit, Domain (`UnitTests/Domain/CategoryTreeTests.cs`, `CategoryTests.cs`):
- `Level_OfTopLevelCategory_IsOne` (AC-5)
- `CanAddChild_WhenParentIsAtLevel9_ReturnsOk` / `CanAddChild_WhenParentIsAtLevel10_ReturnsMaxDepthExceeded` (AC-5)
- `CanMove_WhenDeepestNodeEndsAtLevel10_ReturnsOk` / `CanMove_WhenSubtreeWouldReachLevel11_ReturnsMaxDepthExceeded` (AC-5)
- `CanMove_UnderItself_ReturnsCycle`, `CanMove_UnderOwnDescendant_ReturnsCycle`, `CanMove_ToTopLevel_ReturnsOk` (AC-4)
- `Descendants_ReturnsWholeSubtree` (AC-10), `Path_ReturnsAncestorsFromRoot` (AC-11)
- `Create_TrimsName` (AC-1), `Rename_WithBlankName_ThrowsDomainException` (AC-3)

Unit, Application (`UnitTests/Application/Categories/CategoryServiceTests.cs`):
- `CreateAsync_WhenNameExistsWithDifferentCase_ReturnsNameTaken` (AC-2)
- `CreateAsync_UnderMissingParent_ReturnsNotFound` (AC-1)
- `CreateAsync_UnderLevel10Parent_ReturnsMaxDepthExceeded` (AC-5)
- `RenameAsync_ToNameOfAnotherCategory_ReturnsNameTaken` (AC-3)
- `MoveAsync_IntoDescendant_ReturnsCycle` (AC-4)
- `MoveAsync_WhenSubtreeWouldPassLevel10_ReturnsMaxDepthExceeded` (AC-5)
- `MoveAsync_ToCurrentParent_ReturnsOkWithoutSaving` (AC-4)
- `DeleteAsync_WhenHasChildrenOrProducts_ReturnsNotEmptyWithCounts` (AC-6)
- `GetTreeAsync_ComputesTotalProductCountIncludingDescendants`, `GetTreeAsync_OrdersSiblingsByName` (AC-9)

Integration, persistence (`IntegrationTests/Persistence/`, real SQL Server):
- `Migration_CreatesCaseInsensitiveUniqueNameIndex` (AC-2)
- `DeleteCategory_WithChild_IsRejectedByForeignKey`, `DeleteCategory_WithProduct_IsRejectedByForeignKey` (AC-6)
- `CategorySaveChanges_WhenNameTakenIgnoringCase_ReturnsNameTaken` (AC-2)
- `CountProductsByCategoryAsync_ReturnsOwnProductsPerCategory` (AC-9)

Integration, HTTP (`IntegrationTests/Api/CategoriesApiTests.cs`):
- `PostCategory_WithBlankName_Returns400WithValidationCode` (AC-1)
- `PostCategory_DuplicateNameDifferentCase_Returns409` (AC-2, proves the CI unique index)
- `PostCategory_UnderLevel10_Returns422` (AC-5)
- `PutCategoryParent_ToDescendant_Returns400` (AC-4)
- `PutCategoryParent_ThatExceedsDepth_Returns422` (AC-5, builds a 10-level chain)
- `DeleteCategory_WithProducts_Returns409AndKeepsData`, `DeleteCategory_Empty_Returns204` (AC-6)
- `GetTree_ReturnsSeededHierarchyWithTotals` (AC-9, AC-13)

## 7. Risks and open questions
- Concurrency: two simultaneous moves are not serialized (ADR-0004). Accepted for a single admin.
- Is "unique name" global or per parent? The brief says "every category name must be unique": we read it as **global**. Global uniqueness also makes names safe to show without a path.
- Deleting a non-empty category could alternatively move children up to the parent. Rejected: surprising, and Bob can do it explicitly with Move.

## 8. Task breakdown
T01 — Contracts, T10 — Domain, T11 — Persistence and seed, T12 — API host, T20 — Category service and endpoints, T30 — API integration tests, T42 — Admin UI.

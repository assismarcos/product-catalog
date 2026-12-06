namespace ProductCatalog.Application.Categories;

public sealed record CategoryResponse(int Id, string Name, int? ParentId, int Level);

public sealed record CategoryNode(
    int Id,
    string Name,
    int? ParentId,
    int Level,
    int ProductCount,
    int TotalProductCount,
    IReadOnlyList<CategoryNode> Children);

namespace ProductCatalog.Application.Products;

public sealed record CategoryRef(int Id, string Name);

public sealed record ProductSummary(
    int Id,
    string Slug,
    string Name,
    decimal PriceMin,
    decimal PriceMax,
    string? ImageUrl,
    int CategoryId,
    string CategoryName);

// CategoryPath runs from the top-level category down to the product's own category.
public sealed record ProductDetail(
    int Id,
    string Slug,
    string Name,
    string? Description,
    decimal PriceMin,
    decimal PriceMax,
    string? ImageUrl,
    int CategoryId,
    IReadOnlyList<CategoryRef> CategoryPath,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

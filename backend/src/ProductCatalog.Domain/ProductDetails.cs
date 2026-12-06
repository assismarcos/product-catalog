namespace ProductCatalog.Domain;

public sealed record ProductDetails(
    string Slug,
    string Name,
    string? Description,
    decimal PriceMin,
    decimal PriceMax,
    string? ImageUrl);

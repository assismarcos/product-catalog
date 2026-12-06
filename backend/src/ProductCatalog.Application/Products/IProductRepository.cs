using ProductCatalog.Application.Common;
using ProductCatalog.Domain;

namespace ProductCatalog.Application.Products;

public interface IProductRepository
{
    Task<Product?> GetByIdAsync(int id, CancellationToken ct);

    // null categoryIds means every product; an empty collection means none. Ordered by name.
    Task<IReadOnlyList<ProductSummary>> ListAsync(
        IReadOnlyCollection<int>? categoryIds,
        string? search,
        CancellationToken ct);

    Task<bool> SlugExistsAsync(string slug, int? exceptId, CancellationToken ct);

    void Add(Product product);

    void Remove(Product product);

    // Unique index violations become product.slug_taken.
    Task<Result> SaveChangesAsync(CancellationToken ct);
}

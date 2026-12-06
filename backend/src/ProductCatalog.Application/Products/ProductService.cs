using ProductCatalog.Application.Categories;
using ProductCatalog.Application.Common;

namespace ProductCatalog.Application.Products;

public sealed class ProductService(IProductRepository products, ICategoryRepository categories, TimeProvider clock)
{
    private readonly IProductRepository _products = products;
    private readonly ICategoryRepository _categories = categories;
    private readonly TimeProvider _clock = clock;

    public Task<IReadOnlyList<ProductSummary>> ListAsync(
        IReadOnlyCollection<int>? categoryIds,
        string? search,
        CancellationToken ct) =>
        throw new NotImplementedException();

    public Task<Result<ProductDetail>> GetAsync(int id, CancellationToken ct) =>
        throw new NotImplementedException();

    public Task<Result<ProductDetail>> CreateAsync(ProductRequest request, CancellationToken ct) =>
        throw new NotImplementedException();

    public Task<Result<ProductDetail>> UpdateAsync(int id, ProductRequest request, CancellationToken ct) =>
        throw new NotImplementedException();

    public Task<Result<ProductDetail>> MoveAsync(int id, MoveProductRequest request, CancellationToken ct) =>
        throw new NotImplementedException();

    public Task<Result> DeleteAsync(int id, CancellationToken ct) => throw new NotImplementedException();
}

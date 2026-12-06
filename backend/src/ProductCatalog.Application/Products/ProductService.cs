using ProductCatalog.Application.Categories;
using ProductCatalog.Application.Common;
using ProductCatalog.Domain;

namespace ProductCatalog.Application.Products;

public sealed class ProductService(IProductRepository products, ICategoryRepository categories, TimeProvider clock)
{
    private const int SearchMaxLength = 100;

    private readonly IProductRepository _products = products;
    private readonly ICategoryRepository _categories = categories;
    private readonly TimeProvider _clock = clock;

    public async Task<IReadOnlyList<ProductSummary>> ListAsync(
        IReadOnlyCollection<int>? categoryIds,
        string? search,
        CancellationToken ct)
    {
        var term = SearchTerm(search);
        if (categoryIds is null)
        {
            return await _products.ListAsync(null, term, ct);
        }

        var tree = CategoryTree.From(await _categories.GetAllAsync(ct));

        // DD-02 §5: ids deleted while the storefront was open are ignored; none left means no products, not all.
        var selected = categoryIds.Where(tree.Contains).ToList();
        if (selected.Count == 0)
        {
            return [];
        }

        // AC-10: selecting a category also selects every category below it.
        var expanded = selected.Concat(selected.SelectMany(tree.Descendants)).Distinct().ToList();
        return await _products.ListAsync(expanded, term, ct);
    }

    public async Task<Result<ProductDetail>> GetAsync(int id, CancellationToken ct)
    {
        var product = await _products.GetByIdAsync(id, ct);
        if (product is null)
        {
            return ProductErrors.NotFound(id);
        }

        return ToDetail(product, await _categories.GetAllAsync(ct));
    }

    public async Task<Result<ProductDetail>> CreateAsync(ProductRequest request, CancellationToken ct)
    {
        var categories = await _categories.GetAllAsync(ct);
        var error = await CheckCategoryAndSlugAsync(request, categories, exceptId: null, ct);
        if (error is not null)
        {
            return error;
        }

        Product product;
        try
        {
            product = Product.Create(DetailsOf(request), request.CategoryId, _clock.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return Error.InvalidInput(exception.Message);
        }

        _products.Add(product);
        return await SaveAsync(product, categories, ct);
    }

    public async Task<Result<ProductDetail>> UpdateAsync(int id, ProductRequest request, CancellationToken ct)
    {
        var product = await _products.GetByIdAsync(id, ct);
        if (product is null)
        {
            return ProductErrors.NotFound(id);
        }

        var categories = await _categories.GetAllAsync(ct);
        var error = await CheckCategoryAndSlugAsync(request, categories, exceptId: id, ct);
        if (error is not null)
        {
            return error;
        }

        try
        {
            product.Update(DetailsOf(request), request.CategoryId, _clock.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return Error.InvalidInput(exception.Message);
        }

        return await SaveAsync(product, categories, ct);
    }

    public async Task<Result<ProductDetail>> MoveAsync(int id, MoveProductRequest request, CancellationToken ct)
    {
        var product = await _products.GetByIdAsync(id, ct);
        if (product is null)
        {
            return ProductErrors.NotFound(id);
        }

        var categories = await _categories.GetAllAsync(ct);
        if (!CategoryTree.From(categories).Contains(request.CategoryId))
        {
            return CategoryErrors.NotFound(request.CategoryId);
        }

        product.MoveTo(request.CategoryId, _clock.GetUtcNow());
        return await SaveAsync(product, categories, ct);
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken ct)
    {
        var product = await _products.GetByIdAsync(id, ct);
        if (product is null)
        {
            return ProductErrors.NotFound(id);
        }

        _products.Remove(product);
        return await _products.SaveChangesAsync(ct);
    }

    // DD-02 §5: the term is trimmed and capped before it reaches the LIKE.
    private static string? SearchTerm(string? search)
    {
        var term = search?.Trim();
        if (string.IsNullOrEmpty(term))
        {
            return null;
        }

        return term.Length <= SearchMaxLength ? term : term[..SearchMaxLength];
    }

    private async Task<Error?> CheckCategoryAndSlugAsync(
        ProductRequest request,
        IReadOnlyList<Category> categories,
        int? exceptId,
        CancellationToken ct)
    {
        if (!CategoryTree.From(categories).Contains(request.CategoryId))
        {
            return CategoryErrors.NotFound(request.CategoryId);
        }

        // A friendly pre-check only: the unique index on Slug is the real guard (DD-02 §5).
        var slug = request.Slug.Trim();
        return await _products.SlugExistsAsync(slug, exceptId, ct) ? ProductErrors.SlugTaken(slug) : null;
    }

    private async Task<Result<ProductDetail>> SaveAsync(
        Product product,
        IReadOnlyList<Category> categories,
        CancellationToken ct)
    {
        var saved = await _products.SaveChangesAsync(ct);
        return saved.IsSuccess ? ToDetail(product, categories) : saved.Error;
    }

    private static ProductDetails DetailsOf(ProductRequest request) =>
        new(request.Slug, request.Name, request.Description, request.PriceMin, request.PriceMax, request.ImageUrl);

    private static ProductDetail ToDetail(Product product, IReadOnlyList<Category> categories)
    {
        var names = categories.ToDictionary(c => c.Id, c => c.Name);
        var path = CategoryTree.From(categories)
            .Path(product.CategoryId)
            .Select(id => new CategoryRef(id, names[id]))
            .ToList();

        return new ProductDetail(
            product.Id,
            product.Slug,
            product.Name,
            product.Description,
            product.PriceMin,
            product.PriceMax,
            product.ImageUrl,
            product.CategoryId,
            path,
            product.CreatedAt,
            product.UpdatedAt);
    }
}

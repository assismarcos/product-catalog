using Microsoft.EntityFrameworkCore;
using ProductCatalog.Application.Categories;
using ProductCatalog.Application.Common;
using ProductCatalog.Application.Products;
using ProductCatalog.Domain;
using ProductCatalog.Infrastructure.Persistence;

namespace ProductCatalog.Infrastructure.Repositories;

public sealed class ProductRepository(CatalogDbContext db) : IProductRepository
{
    private readonly CatalogDbContext _db = db;

    public async Task<Product?> GetByIdAsync(int id, CancellationToken ct) =>
        await _db.Products.FindAsync([id], ct);

    public async Task<IReadOnlyList<ProductSummary>> ListAsync(
        IReadOnlyCollection<int>? categoryIds,
        string? search,
        CancellationToken ct)
    {
        if (categoryIds is { Count: 0 })
        {
            return [];
        }

        var products = _db.Products.AsNoTracking();
        if (categoryIds is not null)
        {
            products = products.Where(p => categoryIds.Contains(p.CategoryId));
        }

        // EF Core sends the term as a parameter and escapes LIKE wildcards in it.
        var term = search?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            products = products.Where(p => p.Name.Contains(term));
        }

        return await products
            .Join(_db.Categories, p => p.CategoryId, c => c.Id, (p, c) => new { Product = p, CategoryName = c.Name })
            .OrderBy(x => x.Product.Name)
            .ThenBy(x => x.Product.Id)
            .Select(x => new ProductSummary(
                x.Product.Id,
                x.Product.Slug,
                x.Product.Name,
                x.Product.PriceMin,
                x.Product.PriceMax,
                x.Product.ImageUrl,
                x.Product.CategoryId,
                x.CategoryName))
            .ToListAsync(ct);
    }

    public Task<bool> SlugExistsAsync(string slug, int? exceptId, CancellationToken ct)
    {
        var trimmed = slug.Trim();
        return _db.Products.AnyAsync(p => p.Slug == trimmed && p.Id != exceptId, ct);
    }

    public void Add(Product product) => _db.Products.Add(product);

    public void Remove(Product product) => _db.Products.Remove(product);

    public async Task<Result> SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException exception) when (SqlServerErrors.IsUniqueViolation(exception))
        {
            return ProductErrors.SlugTaken(FailedProduct(exception).Slug);
        }
        catch (DbUpdateException exception) when (SqlServerErrors.IsForeignKeyViolation(exception))
        {
            // The category was deleted between the service check and the save.
            return CategoryErrors.NotFound(FailedProduct(exception).CategoryId);
        }
    }

    private static Product FailedProduct(DbUpdateException exception) =>
        exception.Entries.Select(e => e.Entity).OfType<Product>().First();
}

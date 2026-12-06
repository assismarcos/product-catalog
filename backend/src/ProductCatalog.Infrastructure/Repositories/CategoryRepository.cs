using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using ProductCatalog.Application.Categories;
using ProductCatalog.Application.Common;
using ProductCatalog.Domain;
using ProductCatalog.Infrastructure.Persistence;

namespace ProductCatalog.Infrastructure.Repositories;

public sealed class CategoryRepository(CatalogDbContext db) : ICategoryRepository
{
    private readonly CatalogDbContext _db = db;

    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct) =>
        await _db.Categories.AsNoTracking().ToListAsync(ct);

    public async Task<Category?> GetByIdAsync(int id, CancellationToken ct) =>
        await _db.Categories.FindAsync([id], ct);

    // The column collation is case-insensitive, so this comparison ignores case in SQL (AC-2).
    public Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken ct)
    {
        var trimmed = name.Trim();
        return _db.Categories.AnyAsync(c => c.Name == trimmed && c.Id != exceptId, ct);
    }

    public async Task<IReadOnlyDictionary<int, int>> CountProductsByCategoryAsync(CancellationToken ct) =>
        await _db.Products
            .GroupBy(p => p.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count, ct);

    public void Add(Category category) => _db.Categories.Add(category);

    public void Remove(Category category) => _db.Categories.Remove(category);

    public async Task<Result> SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await _db.SaveChangesAsync(ct);
            return Result.Success();
        }
        catch (DbUpdateException exception) when (SqlServerErrors.IsUniqueViolation(exception))
        {
            return CategoryErrors.NameTaken(FailedCategory(exception.Entries).Name);
        }
        catch (DbUpdateException exception) when (SqlServerErrors.IsForeignKeyViolation(exception))
        {
            return await ForeignKeyErrorAsync(exception.Entries, ct);
        }
    }

    private static Category FailedCategory(IReadOnlyList<EntityEntry> entries) =>
        entries.Select(e => e.Entity).OfType<Category>().First();

    // A delete that lost the race against a new child or product ends here; an insert or move whose
    // parent was deleted meanwhile ends here too.
    private async Task<Error> ForeignKeyErrorAsync(IReadOnlyList<EntityEntry> entries, CancellationToken ct)
    {
        var entry = entries.First(e => e.Entity is Category);
        var category = (Category)entry.Entity;
        if (entry.State != EntityState.Deleted)
        {
            return CategoryErrors.NotFound(category.ParentId ?? category.Id);
        }

        var childCount = await _db.Categories.CountAsync(c => c.ParentId == category.Id, ct);
        var productCount = await _db.Products.CountAsync(p => p.CategoryId == category.Id, ct);
        return CategoryErrors.NotEmpty(childCount, productCount);
    }
}

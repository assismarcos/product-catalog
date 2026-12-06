using ProductCatalog.Application.Common;
using ProductCatalog.Domain;

namespace ProductCatalog.Application.Categories;

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken ct);

    Task<Category?> GetByIdAsync(int id, CancellationToken ct);

    Task<bool> NameExistsAsync(string name, int? exceptId, CancellationToken ct);

    // Own products per category id; categories without products are absent.
    Task<IReadOnlyDictionary<int, int>> CountProductsByCategoryAsync(CancellationToken ct);

    void Add(Category category);

    void Remove(Category category);

    // Unique index violations become category.name_taken and FK violations category.not_empty.
    Task<Result> SaveChangesAsync(CancellationToken ct);
}

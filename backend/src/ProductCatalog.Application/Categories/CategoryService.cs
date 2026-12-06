using ProductCatalog.Application.Common;
using ProductCatalog.Domain;

namespace ProductCatalog.Application.Categories;

// ADR-0004: every rule check loads all categories (a few dozen rows) and asks CategoryTree.
public sealed class CategoryService(ICategoryRepository repository, TimeProvider clock)
{
    private readonly ICategoryRepository _repository = repository;
    private readonly TimeProvider _clock = clock;

    public async Task<IReadOnlyList<CategoryNode>> GetTreeAsync(CancellationToken ct)
    {
        var categories = await _repository.GetAllAsync(ct);
        var counts = await _repository.CountProductsByCategoryAsync(ct);
        var tree = CategoryTree.From(categories);
        var byId = categories.ToDictionary(c => c.Id);

        IReadOnlyList<CategoryNode> NodesUnder(int? parentId, int level) =>
        [
            .. tree.Children(parentId)
                .Select(id => byId[id])
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .Select(c =>
                {
                    var children = NodesUnder(c.Id, level + 1);
                    var own = counts.GetValueOrDefault(c.Id);
                    return new CategoryNode(c.Id, c.Name, c.ParentId, level, own, own + children.Sum(n => n.TotalProductCount), children);
                }),
        ];

        return NodesUnder(null, 1);
    }

    public async Task<Result<CategoryResponse>> GetAsync(int id, CancellationToken ct)
    {
        var categories = await _repository.GetAllAsync(ct);
        var category = categories.SingleOrDefault(c => c.Id == id);
        return category is null
            ? CategoryErrors.NotFound(id)
            : ToResponse(category, CategoryTree.From(categories).Level(id));
    }

    public async Task<Result<CategoryResponse>> CreateAsync(CreateCategoryRequest request, CancellationToken ct)
    {
        Category category;
        try
        {
            category = Category.Create(request.Name, request.ParentId, _clock.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return Error.InvalidInput(exception.Message);
        }

        var categories = await _repository.GetAllAsync(ct);
        var tree = CategoryTree.From(categories);
        var parentLevel = 0;
        if (request.ParentId is int parentId)
        {
            if (!tree.Contains(parentId))
            {
                return CategoryErrors.NotFound(parentId);
            }

            parentLevel = tree.Level(parentId);
            if (tree.CanAddChild(parentId) != TreeCheck.Ok)
            {
                return CategoryErrors.MaxDepthExceeded(
                    $"A subcategory of '{NameOf(categories, parentId)}' would be at level {parentLevel + 1}; the maximum is {CategoryTree.MaxDepth}.");
            }
        }

        if (await _repository.NameExistsAsync(category.Name, null, ct))
        {
            return CategoryErrors.NameTaken(category.Name);
        }

        _repository.Add(category);
        var saved = await _repository.SaveChangesAsync(ct);
        return saved.IsFailure ? saved.Error : ToResponse(category, parentLevel + 1);
    }

    public async Task<Result<CategoryResponse>> RenameAsync(int id, RenameCategoryRequest request, CancellationToken ct)
    {
        var category = await _repository.GetByIdAsync(id, ct);
        if (category is null)
        {
            return CategoryErrors.NotFound(id);
        }

        try
        {
            category.Rename(request.Name, _clock.GetUtcNow());
        }
        catch (DomainException exception)
        {
            return Error.InvalidInput(exception.Message);
        }

        if (await _repository.NameExistsAsync(category.Name, id, ct))
        {
            return CategoryErrors.NameTaken(category.Name);
        }

        var saved = await _repository.SaveChangesAsync(ct);
        if (saved.IsFailure)
        {
            return saved.Error;
        }

        var tree = CategoryTree.From(await _repository.GetAllAsync(ct));
        return ToResponse(category, tree.Level(id));
    }

    public async Task<Result<CategoryResponse>> MoveAsync(int id, MoveCategoryRequest request, CancellationToken ct)
    {
        var categories = await _repository.GetAllAsync(ct);
        var tree = CategoryTree.From(categories);
        if (!tree.Contains(id))
        {
            return CategoryErrors.NotFound(id);
        }

        if (request.ParentId is int parentId && !tree.Contains(parentId))
        {
            return CategoryErrors.NotFound(parentId);
        }

        var newLevel = request.ParentId is int parent ? tree.Level(parent) + 1 : 1;
        var current = categories.Single(c => c.Id == id);
        if (current.ParentId == request.ParentId)
        {
            return ToResponse(current, newLevel);
        }

        switch (tree.CanMove(id, request.ParentId))
        {
            case TreeCheck.Cycle:
                return CategoryErrors.Cycle();
            case TreeCheck.MaxDepthExceeded:
                return CategoryErrors.MaxDepthExceeded(
                    $"Moving '{current.Name}' there would place its deepest subcategory at level {newLevel - 1 + tree.Height(id)}; the maximum is {CategoryTree.MaxDepth}.");
        }

        var category = await _repository.GetByIdAsync(id, ct);
        if (category is null)
        {
            return CategoryErrors.NotFound(id);
        }

        category.MoveTo(request.ParentId, _clock.GetUtcNow());
        var saved = await _repository.SaveChangesAsync(ct);
        return saved.IsFailure ? saved.Error : ToResponse(category, newLevel);
    }

    public async Task<Result> DeleteAsync(int id, CancellationToken ct)
    {
        var tree = CategoryTree.From(await _repository.GetAllAsync(ct));
        if (!tree.Contains(id))
        {
            return CategoryErrors.NotFound(id);
        }

        // The FK without cascade is the real guard; this check gives Bob the counts (AC-6).
        var childCount = tree.Children(id).Count;
        var productCount = (await _repository.CountProductsByCategoryAsync(ct)).GetValueOrDefault(id);
        if (childCount > 0 || productCount > 0)
        {
            return CategoryErrors.NotEmpty(childCount, productCount);
        }

        var category = await _repository.GetByIdAsync(id, ct);
        if (category is null)
        {
            return CategoryErrors.NotFound(id);
        }

        _repository.Remove(category);
        return await _repository.SaveChangesAsync(ct);
    }

    private static CategoryResponse ToResponse(Category category, int level) =>
        new(category.Id, category.Name, category.ParentId, level);

    private static string NameOf(IEnumerable<Category> categories, int id) => categories.Single(c => c.Id == id).Name;
}

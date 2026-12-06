using ProductCatalog.Application.Common;

namespace ProductCatalog.Application.Categories;

public sealed class CategoryService(ICategoryRepository repository, TimeProvider clock)
{
    private readonly ICategoryRepository _repository = repository;
    private readonly TimeProvider _clock = clock;

    public Task<IReadOnlyList<CategoryNode>> GetTreeAsync(CancellationToken ct) =>
        throw new NotImplementedException();

    public Task<Result<CategoryResponse>> GetAsync(int id, CancellationToken ct) =>
        throw new NotImplementedException();

    public Task<Result<CategoryResponse>> CreateAsync(CreateCategoryRequest request, CancellationToken ct) =>
        throw new NotImplementedException();

    public Task<Result<CategoryResponse>> RenameAsync(int id, RenameCategoryRequest request, CancellationToken ct) =>
        throw new NotImplementedException();

    public Task<Result<CategoryResponse>> MoveAsync(int id, MoveCategoryRequest request, CancellationToken ct) =>
        throw new NotImplementedException();

    public Task<Result> DeleteAsync(int id, CancellationToken ct) => throw new NotImplementedException();
}

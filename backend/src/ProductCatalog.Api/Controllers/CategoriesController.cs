using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Api.Http;
using ProductCatalog.Application.Categories;

namespace ProductCatalog.Api.Controllers;

// ADR-0006: actions bind, call one service method and map the result. Reads serve the storefront;
// writes are the admin actions (ADR-0009: no authentication in this version).
[ApiController]
[Route("api/categories")]
public sealed class CategoriesController(CategoryService categories) : ControllerBase
{
    private readonly CategoryService _categories = categories;

    [HttpGet("tree")]
    public async Task<IReadOnlyList<CategoryNode>> GetTree(CancellationToken ct) =>
        await _categories.GetTreeAsync(ct);

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) =>
        this.ToActionResult(await _categories.GetAsync(id, ct));

    [HttpPost]
    public async Task<IActionResult> Create(CreateCategoryRequest request, CancellationToken ct) =>
        this.ToCreatedResult(await _categories.CreateAsync(request, ct), nameof(Get), c => new { id = c.Id });

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Rename(int id, RenameCategoryRequest request, CancellationToken ct) =>
        this.ToActionResult(await _categories.RenameAsync(id, request, ct));

    [HttpPut("{id:int}/parent")]
    public async Task<IActionResult> Move(int id, MoveCategoryRequest request, CancellationToken ct) =>
        this.ToActionResult(await _categories.MoveAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        this.ToActionResult(await _categories.DeleteAsync(id, ct));
}

using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Api.Http;
using ProductCatalog.Application.Products;

namespace ProductCatalog.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsController(ProductService service) : ControllerBase
{
    private readonly ProductService _service = service;

    // A missing categoryIds binds to an empty array, but api.md says no categoryIds means every product.
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int[]? categoryIds,
        [FromQuery] string? search,
        CancellationToken ct) =>
        Ok(await _service.ListAsync(categoryIds is { Length: > 0 } ? categoryIds : null, search, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct) =>
        this.ToActionResult(await _service.GetAsync(id, ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ProductRequest request, CancellationToken ct) =>
        this.ToCreatedResult(await _service.CreateAsync(request, ct), nameof(Get), p => new { id = p.Id });

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] ProductRequest request, CancellationToken ct) =>
        this.ToActionResult(await _service.UpdateAsync(id, request, ct));

    [HttpPut("{id:int}/category")]
    public async Task<IActionResult> Move(int id, [FromBody] MoveProductRequest request, CancellationToken ct) =>
        this.ToActionResult(await _service.MoveAsync(id, request, ct));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        this.ToActionResult(await _service.DeleteAsync(id, ct));
}

using ProductCatalog.Application.Common;

namespace ProductCatalog.Application.Products;

// Codes are the contract with the UI (docs/api.md, error catalog).
public static class ProductErrors
{
    public static Error NotFound(int id) =>
        Error.NotFound("product.not_found", $"Product {id} was not found.");

    public static Error SlugTaken(string slug) =>
        Error.Conflict("product.slug_taken", $"Another product already uses the code '{slug}'.");
}

using ProductCatalog.Application.Common;

namespace ProductCatalog.Application.Categories;

// Codes are the contract with the UI (docs/api.md, error catalog).
public static class CategoryErrors
{
    public static Error NotFound(int id) =>
        Error.NotFound("category.not_found", $"Category {id} was not found.");

    public static Error NameTaken(string name) =>
        Error.Conflict("category.name_taken", $"A category named '{name}' already exists.");

    public static Error Cycle() =>
        Error.Validation("category.cycle", "A category cannot be moved under itself or one of its subcategories.");

    public static Error MaxDepthExceeded(string detail) =>
        Error.RuleViolation("category.max_depth_exceeded", detail);

    public static Error NotEmpty(int childCount, int productCount) =>
        Error.Conflict(
            "category.not_empty",
            $"The category still has {childCount} subcategories and {productCount} products. Move or delete them first.");
}

using System.ComponentModel.DataAnnotations;
using ProductCatalog.Domain;

namespace ProductCatalog.Application.Categories;

public sealed record CreateCategoryRequest(
    [Required, StringLength(Category.NameMaxLength)] string Name,
    int? ParentId);

public sealed record RenameCategoryRequest(
    [Required, StringLength(Category.NameMaxLength)] string Name);

public sealed record MoveCategoryRequest(int? ParentId);

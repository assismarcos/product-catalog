using System.ComponentModel.DataAnnotations;
using ProductCatalog.Domain;

namespace ProductCatalog.Application.Products;

public sealed record ProductRequest(
    [Required, StringLength(Product.SlugMaxLength), RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$")] string Slug,
    [Required, StringLength(Product.NameMaxLength)] string Name,
    [StringLength(Product.DescriptionMaxLength)] string? Description,
    [Range(0, 999_999.99)] decimal PriceMin,
    [Range(0, 999_999.99)] decimal PriceMax,
    [Url, StringLength(Product.ImageUrlMaxLength)] string? ImageUrl,
    int CategoryId);

public sealed record MoveProductRequest(int CategoryId);

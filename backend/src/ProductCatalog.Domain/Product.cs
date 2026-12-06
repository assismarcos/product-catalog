namespace ProductCatalog.Domain;

public sealed class Product
{
    public const int SlugMaxLength = 100;
    public const int NameMaxLength = 150;
    public const int DescriptionMaxLength = 2000;
    public const int ImageUrlMaxLength = 500;

    private Product()
    {
    }

    public int Id { get; private set; }

    public string Slug { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public decimal PriceMin { get; private set; }

    public decimal PriceMax { get; private set; }

    public string? ImageUrl { get; private set; }

    public int CategoryId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Product Create(ProductDetails details, int categoryId, DateTimeOffset now) =>
        throw new NotImplementedException();

    public void Update(ProductDetails details, int categoryId, DateTimeOffset now) =>
        throw new NotImplementedException();

    public void MoveTo(int categoryId, DateTimeOffset now) => throw new NotImplementedException();
}

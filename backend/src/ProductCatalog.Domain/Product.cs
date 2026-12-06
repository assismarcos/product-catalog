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

    public static Product Create(ProductDetails details, int categoryId, DateTimeOffset now)
    {
        var product = new Product { CreatedAt = now };
        product.Update(details, categoryId, now);
        return product;
    }

    public void Update(ProductDetails details, int categoryId, DateTimeOffset now)
    {
        if (details.PriceMin < 0)
        {
            throw new DomainException("Price from cannot be negative.");
        }

        if (details.PriceMax < details.PriceMin)
        {
            throw new DomainException("Price to must be greater than or equal to price from.");
        }

        Slug = Guard.RequiredText(details.Slug, SlugMaxLength, "Code");
        Name = Guard.RequiredText(details.Name, NameMaxLength, "Name");
        Description = Guard.OptionalText(details.Description, DescriptionMaxLength, "Description");
        ImageUrl = ValidImageUrl(details.ImageUrl);
        PriceMin = details.PriceMin;
        PriceMax = details.PriceMax;
        CategoryId = categoryId;
        UpdatedAt = now;
    }

    public void MoveTo(int categoryId, DateTimeOffset now)
    {
        CategoryId = categoryId;
        UpdatedAt = now;
    }

    // [Url] on the request also accepts ftp:, so the http(s) rule of the spec lives here (DD-02 §5).
    private static string? ValidImageUrl(string? value)
    {
        var url = Guard.OptionalText(value, ImageUrlMaxLength, "Image URL");
        if (url is null)
        {
            return null;
        }

        var isHttp = Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        return isHttp ? url : throw new DomainException("Image URL must be an absolute http or https address.");
    }
}

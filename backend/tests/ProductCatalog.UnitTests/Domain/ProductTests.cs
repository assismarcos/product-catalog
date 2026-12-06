using Microsoft.Extensions.Time.Testing;
using ProductCatalog.Domain;

namespace ProductCatalog.UnitTests.Domain;

public class ProductTests
{
    private static DateTimeOffset Now => new(2026, 12, 6, 15, 0, 0, TimeSpan.Zero);

    private static ProductDetails ValidDetails => new(
        "door-hangers", "Door Hangers", "Die-cut hangers for local campaigns.", 35m, 220m,
        "https://placehold.co/600x400/png?text=Door+Hangers");

    [Fact]
    public void Create_WithValidDetails_TrimsTextAndSetsTimestamps()
    {
        // Act
        var product = Product.Create(ValidDetails with { Name = "  Door Hangers ", Description = "  " }, 4, Now);

        // Assert
        product.Name.ShouldBe("Door Hangers"); // AC-7
        product.Description.ShouldBeNull();
        product.PriceMin.ShouldBe(35m);
        product.PriceMax.ShouldBe(220m);
        product.CategoryId.ShouldBe(4);
        product.CreatedAt.ShouldBe(Now);
        product.UpdatedAt.ShouldBe(Now);
    }

    [Fact]
    public void Create_WhenPriceMaxLowerThanMin_ThrowsDomainException()
    {
        // Arrange
        var details = ValidDetails with { PriceMin = 100m, PriceMax = 99.99m };

        // Act and assert
        Should.Throw<DomainException>(() => Product.Create(details, 4, Now)); // AC-7
    }

    [Fact]
    public void Create_WithNegativePrice_ThrowsDomainException()
    {
        // Arrange
        var details = ValidDetails with { PriceMin = -1m };

        // Act and assert
        Should.Throw<DomainException>(() => Product.Create(details, 4, Now)); // AC-7
    }

    [Theory]
    [InlineData("ftp://example.com/image.png")]
    [InlineData("javascript:alert(1)")]
    [InlineData("/images/door-hangers.png")]
    public void Create_WithNonHttpImageUrl_ThrowsDomainException(string imageUrl)
    {
        // Arrange
        var details = ValidDetails with { ImageUrl = imageUrl };

        // Act and assert
        Should.Throw<DomainException>(() => Product.Create(details, 4, Now)); // AC-7
    }

    [Fact]
    public void Create_WithBlankSlug_ThrowsDomainException()
    {
        // Arrange
        var details = ValidDetails with { Slug = " " };

        // Act and assert
        Should.Throw<DomainException>(() => Product.Create(details, 4, Now)); // AC-7
    }

    [Fact]
    public void Update_ReplacesDetailsCategoryAndUpdatedAt()
    {
        // Arrange
        var product = Product.Create(ValidDetails, 4, Now);
        var later = Now.AddHours(1);

        // Act
        product.Update(ValidDetails with { Name = "Door Hangers XL", ImageUrl = null }, 3, later);

        // Assert
        product.Name.ShouldBe("Door Hangers XL"); // AC-7
        product.ImageUrl.ShouldBeNull();
        product.CategoryId.ShouldBe(3);
        product.UpdatedAt.ShouldBe(later);
        product.CreatedAt.ShouldBe(Now);
    }

    [Fact]
    public void MoveTo_ChangesCategoryAndUpdatedAt()
    {
        // Arrange
        var clock = new FakeTimeProvider(Now);
        var product = Product.Create(ValidDetails, 4, clock.GetUtcNow());
        clock.Advance(TimeSpan.FromMinutes(30));

        // Act
        product.MoveTo(3, clock.GetUtcNow());

        // Assert
        product.CategoryId.ShouldBe(3); // AC-8
        product.UpdatedAt.ShouldBe(Now.AddMinutes(30));
        product.CreatedAt.ShouldBe(Now);
    }
}

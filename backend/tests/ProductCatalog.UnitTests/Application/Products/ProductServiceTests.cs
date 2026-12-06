using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using ProductCatalog.Application.Categories;
using ProductCatalog.Application.Common;
using ProductCatalog.Application.Products;
using ProductCatalog.Domain;

namespace ProductCatalog.UnitTests.Application.Products;

public class ProductServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 15, 0, 0, TimeSpan.Zero);

    private static readonly IReadOnlyList<ProductSummary> Summaries =
    [
        new(1, "business-cards", "Business Cards", 15m, 100m, null, 3, "Business Essentials"),
    ];

    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly FakeTimeProvider _clock = new(Now);
    private readonly ProductService _service;
    private IReadOnlyCollection<int>? _listedCategoryIds;
    private string? _listedSearch;

    public ProductServiceTests()
    {
        _categories.GetAllAsync(Arg.Any<CancellationToken>()).Returns(SampleCategories());
        _products
            .ListAsync(
                Arg.Do<IReadOnlyCollection<int>?>(ids => _listedCategoryIds = ids),
                Arg.Do<string?>(search => _listedSearch = search),
                Arg.Any<CancellationToken>())
            .Returns(Summaries);
        _products.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Success());
        _service = new ProductService(_products, _categories, _clock);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ProductRequest ValidRequest => new(
        "door-hangers", "Door Hangers", "Die-cut hangers for local campaigns.", 35m, 220m,
        "https://placehold.co/600x400/png?text=Door+Hangers", 4);

    [Fact]
    public async Task ListAsync_WithoutCategoryIds_ReturnsAllProducts()
    {
        // Act
        var result = await _service.ListAsync(null, null, Ct);

        // Assert
        result.ShouldBeSameAs(Summaries); // AC-10
        await _products.Received(1).ListAsync(null, null, Arg.Any<CancellationToken>());
        await _categories.DidNotReceive().GetAllAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ListAsync_WithParentSelected_IncludesDescendantCategories()
    {
        // Act
        await _service.ListAsync([2], null, Ct);

        // Assert
        _listedCategoryIds.ShouldBe([2, 3, 4], ignoreOrder: true); // AC-10
    }

    [Fact]
    public async Task ListAsync_WithTwoCategories_ReturnsUnion()
    {
        // Act
        var result = await _service.ListAsync([2, 7], null, Ct);

        // Assert
        _listedCategoryIds.ShouldBe([2, 3, 4, 7], ignoreOrder: true); // AC-10
        result.ShouldBeSameAs(Summaries);
    }

    [Fact]
    public async Task ListAsync_WithCategoryAndItsChildSelected_PassesEachIdOnce()
    {
        // Act
        await _service.ListAsync([2, 3], null, Ct);

        // Assert
        _listedCategoryIds.ShouldBe([2, 3, 4], ignoreOrder: true); // AC-10
    }

    [Fact]
    public async Task ListAsync_WithUnknownCategoryId_IgnoresIt()
    {
        // Act
        await _service.ListAsync([8, 99], null, Ct);

        // Assert
        _listedCategoryIds.ShouldBe([8]); // AC-10
    }

    [Fact]
    public async Task ListAsync_WithOnlyUnknownCategoryIds_ReturnsEmpty()
    {
        // Act
        var result = await _service.ListAsync([98, 99], null, Ct);

        // Assert
        result.ShouldBeEmpty(); // AC-10
        await _products.DidNotReceive().ListAsync(
            Arg.Any<IReadOnlyCollection<int>?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("  card  ", "card")]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public async Task ListAsync_WithSearch_PassesTrimmedTermOrNull(string? search, string? expected)
    {
        // Act
        await _service.ListAsync(null, search, Ct);

        // Assert
        _listedSearch.ShouldBe(expected); // DD-02 §5
    }

    [Fact]
    public async Task ListAsync_WithLongSearch_CutsTermTo100Characters()
    {
        // Act
        await _service.ListAsync(null, new string('a', 150), Ct);

        // Assert
        _listedSearch.ShouldBe(new string('a', 100)); // DD-02 §5
    }

    [Fact]
    public async Task GetAsync_ReturnsCategoryPathFromRoot()
    {
        // Arrange
        _products.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(BusinessCardsIn(3));

        // Act
        var result = await _service.GetAsync(5, Ct);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(5);
        result.Value.Slug.ShouldBe("business-cards");
        result.Value.CategoryId.ShouldBe(3);
        result.Value.CategoryPath.ShouldBe( // AC-11
        [
            new CategoryRef(1, "Print Products"),
            new CategoryRef(2, "Business"),
            new CategoryRef(3, "Business Essentials"),
        ]);
    }

    [Fact]
    public async Task GetAsync_WhenMissing_ReturnsNotFound()
    {
        // Act
        var result = await _service.GetAsync(5, Ct);

        // Assert
        result.Error.ShouldNotBeNull().Code.ShouldBe("product.not_found"); // AC-11
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_AddsProductAndReturnsDetail()
    {
        // Act
        var result = await _service.CreateAsync(ValidRequest, Ct);

        // Assert
        result.IsSuccess.ShouldBeTrue(); // AC-7
        result.Value.Slug.ShouldBe("door-hangers");
        result.Value.CategoryPath.Select(c => c.Id).ShouldBe([1, 2, 4]);
        result.Value.CreatedAt.ShouldBe(Now);
        _products.Received(1).Add(Arg.Is<Product>(p => p.Slug == "door-hangers" && p.CategoryId == 4));
        await _products.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_WithMissingCategory_ReturnsNotFound()
    {
        // Act
        var result = await _service.CreateAsync(ValidRequest with { CategoryId = 99 }, Ct);

        // Assert
        result.Error.ShouldNotBeNull().Code.ShouldBe("category.not_found"); // AC-7
        _products.DidNotReceive().Add(Arg.Any<Product>());
    }

    [Fact]
    public async Task CreateAsync_WithTakenSlug_ReturnsSlugTaken()
    {
        // Arrange
        _products.SlugExistsAsync("door-hangers", null, Arg.Any<CancellationToken>()).Returns(true);

        // Act
        var result = await _service.CreateAsync(ValidRequest, Ct);

        // Assert
        result.Error.ShouldNotBeNull().Code.ShouldBe("product.slug_taken"); // AC-7
        _products.DidNotReceive().Add(Arg.Any<Product>());
    }

    [Fact]
    public async Task CreateAsync_WhenPriceMaxLowerThanMin_ReturnsValidation()
    {
        // Act
        var result = await _service.CreateAsync(ValidRequest with { PriceMin = 100m, PriceMax = 99.99m }, Ct);

        // Assert
        result.Error.ShouldNotBeNull().Code.ShouldBe("validation"); // AC-7
        _products.DidNotReceive().Add(Arg.Any<Product>());
    }

    [Fact]
    public async Task CreateAsync_WhenSaveReportsSlugTaken_ReturnsSlugTaken()
    {
        // Arrange: another request took the slug between the pre-check and the save
        _products.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(Result.Failure(ProductErrors.SlugTaken("door-hangers")));

        // Act
        var result = await _service.CreateAsync(ValidRequest, Ct);

        // Assert
        result.Error.ShouldNotBeNull().Code.ShouldBe("product.slug_taken"); // AC-7
    }

    [Fact]
    public async Task UpdateAsync_WhenMissing_ReturnsNotFound()
    {
        // Act
        var result = await _service.UpdateAsync(5, ValidRequest, Ct);

        // Assert
        result.Error.ShouldNotBeNull().Code.ShouldBe("product.not_found"); // AC-7
        await _products.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_WithValidRequest_ReplacesDetailsAndIgnoresOwnSlug()
    {
        // Arrange
        _products.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(BusinessCardsIn(3));
        _clock.Advance(TimeSpan.FromHours(1));

        // Act
        var result = await _service.UpdateAsync(5, ValidRequest, Ct);

        // Assert
        result.IsSuccess.ShouldBeTrue(); // AC-7
        result.Value.Name.ShouldBe("Door Hangers");
        result.Value.CategoryId.ShouldBe(4);
        result.Value.CreatedAt.ShouldBe(Now);
        result.Value.UpdatedAt.ShouldBe(Now.AddHours(1));
        await _products.Received(1).SlugExistsAsync("door-hangers", 5, Arg.Any<CancellationToken>());
        await _products.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MoveAsync_ToMissingCategory_ReturnsNotFound()
    {
        // Arrange
        _products.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(BusinessCardsIn(3));

        // Act
        var result = await _service.MoveAsync(5, new MoveProductRequest(99), Ct);

        // Assert
        result.Error.ShouldNotBeNull().Code.ShouldBe("category.not_found"); // AC-8
        await _products.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MoveAsync_WhenProductMissing_ReturnsNotFound()
    {
        // Act
        var result = await _service.MoveAsync(5, new MoveProductRequest(8), Ct);

        // Assert
        result.Error.ShouldNotBeNull().Code.ShouldBe("product.not_found"); // AC-8
    }

    [Fact]
    public async Task MoveAsync_ToExistingCategory_ChangesCategoryAndSaves()
    {
        // Arrange
        _products.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(BusinessCardsIn(3));

        // Act
        var result = await _service.MoveAsync(5, new MoveProductRequest(8), Ct);

        // Assert
        result.IsSuccess.ShouldBeTrue(); // AC-8
        result.Value.CategoryId.ShouldBe(8);
        result.Value.CategoryPath.Select(c => c.Id).ShouldBe([1, 8]);
        await _products.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteAsync_WhenMissing_ReturnsNotFound()
    {
        // Act
        var result = await _service.DeleteAsync(5, Ct);

        // Assert
        result.Error.ShouldNotBeNull().Code.ShouldBe("product.not_found"); // AC-7
        _products.DidNotReceive().Remove(Arg.Any<Product>());
    }

    [Fact]
    public async Task DeleteAsync_WhenFound_RemovesAndSaves()
    {
        // Arrange
        var product = BusinessCardsIn(3);
        _products.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(product);

        // Act
        var result = await _service.DeleteAsync(5, Ct);

        // Assert
        result.IsSuccess.ShouldBeTrue(); // AC-7
        _products.Received(1).Remove(product);
        await _products.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    // Print Products (1) > Business (2) > Business Essentials (3), Marketing (4); Print Products (1) > Specialty (7), Signage (8)
    private static IReadOnlyList<Category> SampleCategories() =>
    [
        WithId(Category.Create("Print Products", null, Now), 1),
        WithId(Category.Create("Business", 1, Now), 2),
        WithId(Category.Create("Business Essentials", 2, Now), 3),
        WithId(Category.Create("Marketing", 2, Now), 4),
        WithId(Category.Create("Specialty", 1, Now), 7),
        WithId(Category.Create("Signage", 1, Now), 8),
    ];

    private static Product BusinessCardsIn(int categoryId) => WithId(
        Product.Create(new ProductDetails("business-cards", "Business Cards", null, 15m, 100m, null), categoryId, Now),
        5);

    // Entities get their Id from the database (Create leaves it at 0), so tests set it through reflection.
    private static T WithId<T>(T entity, int id)
        where T : class
    {
        typeof(T).GetProperty("Id")!.SetValue(entity, id);
        return entity;
    }
}

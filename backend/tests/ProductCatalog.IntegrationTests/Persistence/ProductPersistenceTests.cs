using ProductCatalog.Domain;
using ProductCatalog.Infrastructure.Repositories;
using ProductCatalog.IntegrationTests.Fixtures;

namespace ProductCatalog.IntegrationTests.Persistence;

[Collection(SqlServerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ProductPersistenceTests(SqlServerFixture fixture) : DatabaseTestBase(fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ProductSaveChanges_WhenSlugTaken_ReturnsSlugTaken()
    {
        // Arrange
        var category = await AddCategoryAsync("Business Essentials");
        await AddProductAsync("business-cards", "Business Cards", category.Id);
        await using var db = NewContext();
        var repository = new ProductRepository(db);
        repository.Add(Product.Create(new ProductDetails("business-cards", "Cards", null, 1m, 2m, null), category.Id, Now));

        // Act
        var result = await repository.SaveChangesAsync(Ct);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("product.slug_taken"); // AC-7
    }

    [Fact]
    public async Task SlugExistsAsync_IgnoresTheExceptedProduct()
    {
        // Arrange
        var category = await AddCategoryAsync("Business Essentials");
        var cards = await AddProductAsync("business-cards", "Business Cards", category.Id);
        await using var db = NewContext();
        var repository = new ProductRepository(db);

        // Act and assert
        (await repository.SlugExistsAsync("business-cards", null, Ct)).ShouldBeTrue(); // AC-7
        (await repository.SlugExistsAsync("business-cards", cards.Id, Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task ListAsync_FiltersByCategoryIdsAndSearch_OrderedByName()
    {
        // Arrange
        var essentials = await AddCategoryAsync("Business Essentials");
        var marketing = await AddCategoryAsync("Marketing Materials");
        var stationery = await AddCategoryAsync("Publishing & Stationery");
        await AddProductAsync("letterheads", "Letterheads", essentials.Id);
        await AddProductAsync("business-cards", "Business Cards", essentials.Id);
        await AddProductAsync("postcards", "Postcards", marketing.Id);
        await AddProductAsync("calendars", "Calendars", stationery.Id);
        await using var db = NewContext();
        var repository = new ProductRepository(db);

        // Act
        var inTwoCategories = await repository.ListAsync([essentials.Id, marketing.Id], null, Ct);
        var searched = await repository.ListAsync([essentials.Id, marketing.Id], "card", Ct);
        var all = await repository.ListAsync(null, null, Ct);

        // Assert
        inTwoCategories.Select(p => p.Name).ShouldBe(["Business Cards", "Letterheads", "Postcards"]); // AC-10
        searched.Select(p => p.Name).ShouldBe(["Business Cards", "Postcards"]);
        searched[0].CategoryName.ShouldBe("Business Essentials");
        all.Count.ShouldBe(4);
    }

    [Fact]
    public async Task ListAsync_WithEmptyCategoryIds_ReturnsNothing()
    {
        // Arrange
        var category = await AddCategoryAsync("Business Essentials");
        await AddProductAsync("business-cards", "Business Cards", category.Id);
        await using var db = NewContext();
        var repository = new ProductRepository(db);

        // Act
        var products = await repository.ListAsync([], null, Ct);

        // Assert
        products.ShouldBeEmpty(); // AC-10
    }
}

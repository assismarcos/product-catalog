using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using ProductCatalog.Infrastructure.Persistence.Seed;
using ProductCatalog.IntegrationTests.Fixtures;

namespace ProductCatalog.IntegrationTests.Persistence;

[Collection(SqlServerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CatalogSeederTests(SqlServerFixture fixture) : DatabaseTestBase(fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Seed_OnEmptyDatabase_Creates17CategoriesAnd100Products()
    {
        // Arrange
        await using var db = NewContext();
        var seeder = new CatalogSeeder(db, new FakeTimeProvider(Now));

        // Act
        await seeder.SeedAsync(Ct);

        // Assert
        await using var check = NewContext();
        (await check.Categories.CountAsync(Ct)).ShouldBe(17); // AC-13
        (await check.Products.CountAsync(Ct)).ShouldBe(100);
        var essentials = await check.Categories.SingleAsync(c => c.Name == "Business Essentials", Ct);
        var business = await check.Categories.SingleAsync(c => c.Name == "Business", Ct);
        essentials.ParentId.ShouldBe(business.Id);
        var cards = await check.Products.SingleAsync(p => p.Slug == "business-cards", Ct);
        cards.CategoryId.ShouldBe(essentials.Id);
        cards.PriceMin.ShouldBe(15m);
        cards.PriceMax.ShouldBe(100m);
        cards.ImageUrl.ShouldBe("https://placehold.co/600x400/png?text=Business+Cards");
    }

    [Fact]
    public async Task Seed_RunTwice_DoesNothingSecondTime()
    {
        // Arrange
        await using (var first = NewContext())
        {
            await new CatalogSeeder(first, new FakeTimeProvider(Now)).SeedAsync(Ct);
        }

        await using var db = NewContext();

        // Act
        await new CatalogSeeder(db, new FakeTimeProvider(Now)).SeedAsync(Ct);

        // Assert
        await using var check = NewContext();
        (await check.Categories.CountAsync(Ct)).ShouldBe(17); // AC-13
        (await check.Products.CountAsync(Ct)).ShouldBe(100);
    }
}

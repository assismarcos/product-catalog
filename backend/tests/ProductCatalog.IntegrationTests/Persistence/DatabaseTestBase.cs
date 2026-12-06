using ProductCatalog.Domain;
using ProductCatalog.Infrastructure.Persistence;
using ProductCatalog.IntegrationTests.Fixtures;

namespace ProductCatalog.IntegrationTests.Persistence;

// Every database test starts from empty tables (Respawn) and creates its data through the entities.
public abstract class DatabaseTestBase(SqlServerFixture fixture) : IAsyncLifetime
{
    protected static DateTimeOffset Now => new(2026, 12, 6, 15, 0, 0, TimeSpan.Zero);

    protected SqlServerFixture Fixture { get; } = fixture;

    public async ValueTask InitializeAsync() => await Fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    protected async Task<Category> AddCategoryAsync(string name, int? parentId = null)
    {
        await using var db = Fixture.CreateDbContext();
        var category = Category.Create(name, parentId, Now);
        db.Categories.Add(category);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return category;
    }

    protected async Task<Product> AddProductAsync(string slug, string name, int categoryId)
    {
        await using var db = Fixture.CreateDbContext();
        var product = Product.Create(new ProductDetails(slug, name, null, 10m, 20m, null), categoryId, Now);
        db.Products.Add(product);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        return product;
    }

    protected CatalogDbContext NewContext() => Fixture.CreateDbContext();
}

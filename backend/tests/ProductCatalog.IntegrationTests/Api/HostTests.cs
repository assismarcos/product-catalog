using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using ProductCatalog.IntegrationTests.Fixtures;

namespace ProductCatalog.IntegrationTests.Api;

[Collection(SqlServerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class HostTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task GetHealth_WhenDatabaseIsUp_Returns200()
    {
        // Arrange
        await using var factory = new CatalogApiFactory(fixture);
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/health", Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task GetOpenApiDocument_InDevelopment_Returns200()
    {
        // Arrange
        await using var factory = new CatalogApiFactory(fixture);
        using var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync("/openapi/v1.json", Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldContain("\"openapi\"");
    }

    [Fact]
    public async Task Startup_InDevelopmentWithInitializeOnStartup_SeedsTheEmptyDatabase()
    {
        // Arrange
        await using var factory = new CatalogApiFactory(fixture)
            .WithWebHostBuilder(builder => builder.UseSetting("Database:InitializeOnStartup", "true"));

        // Act
        using var client = factory.CreateClient();

        // Assert
        await using var db = fixture.CreateDbContext();
        (await db.Categories.CountAsync(Ct)).ShouldBe(7); // AC-13
        (await db.Products.CountAsync(Ct)).ShouldBe(19);
    }
}

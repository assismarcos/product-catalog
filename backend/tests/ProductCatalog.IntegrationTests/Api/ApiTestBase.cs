using System.Net.Http.Json;
using Microsoft.Extensions.Time.Testing;
using ProductCatalog.Application.Categories;
using ProductCatalog.Application.Products;
using ProductCatalog.Infrastructure.Persistence.Seed;
using ProductCatalog.IntegrationTests.Fixtures;

namespace ProductCatalog.IntegrationTests.Api;

// Every API test starts from empty tables and talks to the real host over HTTP (ADR-0008).
public abstract class ApiTestBase(SqlServerFixture fixture) : IAsyncLifetime
{
    private CatalogApiFactory? _factory;

    protected SqlServerFixture Fixture { get; } = fixture;

    protected HttpClient Client { get; private set; } = null!;

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await Fixture.ResetAsync();
        _factory = new CatalogApiFactory(Fixture);
        Client = _factory.CreateClient();
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        GC.SuppressFinalize(this);
    }

    // Startup seeding is off in the factory, so tests that need the brief's catalog load it here (AC-13).
    protected async Task SeedSampleCatalogAsync()
    {
        await using var db = Fixture.CreateDbContext();
        await new CatalogSeeder(db, new FakeTimeProvider(DateTimeOffset.UtcNow)).SeedAsync(Ct);
    }

    protected async Task<CategoryResponse> CreateCategoryAsync(string name, int? parentId = null)
    {
        var response = await Client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest(name, parentId), Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CategoryResponse>(Ct))!;
    }

    // "Level n" is at level n; returns the categories from the top level down.
    protected async Task<List<CategoryResponse>> CreateChainAsync(int length)
    {
        var chain = new List<CategoryResponse>();
        for (var level = 1; level <= length; level++)
        {
            chain.Add(await CreateCategoryAsync($"Level {level}", chain.LastOrDefault()?.Id));
        }

        return chain;
    }

    protected async Task<HttpResponseMessage> PostProductAsync(string slug, int categoryId) =>
        await Client.PostAsJsonAsync(
            "/api/products",
            new ProductRequest(slug, $"Product {slug}", null, 10m, 20m, null, categoryId),
            Ct);

    protected async Task<IReadOnlyList<CategoryNode>> GetTreeAsync() =>
        (await Client.GetFromJsonAsync<IReadOnlyList<CategoryNode>>("/api/categories/tree", Ct))!;

    protected static CategoryNode FindNode(IEnumerable<CategoryNode> nodes, string name) =>
        nodes.Select(n => n.Name == name ? n : FindNodeOrNull(n.Children, name)).First(n => n is not null)!;

    protected static async Task<Problem> ReadProblemAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Problem>(Ct))!;

    private static CategoryNode? FindNodeOrNull(IEnumerable<CategoryNode> nodes, string name) =>
        nodes.Select(n => n.Name == name ? n : FindNodeOrNull(n.Children, name)).FirstOrDefault(n => n is not null);

    protected sealed record Problem(int Status, string Code, string? Detail, Dictionary<string, string[]>? Errors);
}

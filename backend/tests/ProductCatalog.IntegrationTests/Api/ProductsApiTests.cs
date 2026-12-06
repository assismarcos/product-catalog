using System.Net;
using System.Net.Http.Json;
using ProductCatalog.Application.Products;
using ProductCatalog.IntegrationTests.Fixtures;

namespace ProductCatalog.IntegrationTests.Api;

[Collection(SqlServerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ProductsApiTests(SqlServerFixture fixture) : ApiTestBase(fixture)
{
    [Fact]
    public async Task PostProduct_Valid_Returns201WithLocation()
    {
        // Arrange
        var signage = await CreateCategoryAsync("Signage");

        // Act
        var response = await PostProductAsync("yard-signs", signage.Id);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created); // AC-7
        var created = await response.Content.ReadFromJsonAsync<ProductDetail>(Ct);
        response.Headers.Location!.AbsolutePath.ShouldBe($"/api/products/{created.ShouldNotBeNull().Id}");
        created.CategoryPath.Select(c => c.Name).ShouldBe(["Signage"]);
    }

    [Fact]
    public async Task PostProduct_DuplicateSlug_Returns409()
    {
        // Arrange
        var signage = await CreateCategoryAsync("Signage");
        (await PostProductAsync("yard-signs", signage.Id)).EnsureSuccessStatusCode();

        // Act
        var response = await PostProductAsync("yard-signs", signage.Id);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict); // AC-7
        (await ReadProblemAsync(response)).Code.ShouldBe("product.slug_taken");
    }

    [Fact]
    public async Task PutProductCategory_MovesProduct()
    {
        // Arrange
        var signage = await CreateCategoryAsync("Signage");
        var banners = await CreateCategoryAsync("Banners");
        var product = await (await PostProductAsync("vinyl-banner", signage.Id)).Content.ReadFromJsonAsync<ProductDetail>(Ct);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/products/{product!.Id}/category", new MoveProductRequest(banners.Id), Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK); // AC-8
        (await response.Content.ReadFromJsonAsync<ProductDetail>(Ct))!.CategoryId.ShouldBe(banners.Id);
        var inBanners = await Client.GetFromJsonAsync<List<ProductSummary>>($"/api/products?categoryIds={banners.Id}", Ct);
        inBanners.ShouldNotBeNull().ShouldHaveSingleItem().Slug.ShouldBe("vinyl-banner");
    }

    [Fact]
    public async Task GetProducts_WithBusinessAndSpecialty_ReturnsFourteenSeededProducts()
    {
        // Arrange
        await SeedSampleCatalogAsync();
        var tree = await GetTreeAsync();
        var business = FindNode(tree, "Business").Id;
        var specialty = FindNode(tree, "Specialty & Custom").Id;

        // Act
        var response = await Client.GetAsync($"/api/products?categoryIds={business}&categoryIds={specialty}", Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK); // AC-10
        var products = await response.Content.ReadFromJsonAsync<List<ProductSummary>>(Ct);
        products.ShouldNotBeNull().Count.ShouldBe(14);
        products.ShouldContain(p => p.Slug == "business-cards");
        products.ShouldContain(p => p.Slug == "certificates");
    }

    [Fact]
    public async Task GetProducts_WithoutFilter_ReturnsAllSeededProducts()
    {
        // Arrange
        await SeedSampleCatalogAsync();

        // Act
        var response = await Client.GetAsync("/api/products", Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK); // AC-10
        var products = await response.Content.ReadFromJsonAsync<List<ProductSummary>>(Ct);
        products.ShouldNotBeNull().Count.ShouldBe(19);
        products.Select(p => p.Name).ShouldBeInOrder(SortDirection.Ascending, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetProduct_ReturnsCategoryPath()
    {
        // Arrange
        await SeedSampleCatalogAsync();
        var all = await Client.GetFromJsonAsync<List<ProductSummary>>("/api/products?search=business%20cards", Ct);
        var businessCards = all.ShouldNotBeNull().Single(p => p.Slug == "business-cards");

        // Act
        var response = await Client.GetAsync($"/api/products/{businessCards.Id}", Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK); // AC-11
        var detail = await response.Content.ReadFromJsonAsync<ProductDetail>(Ct);
        detail.ShouldNotBeNull().CategoryPath.Select(c => c.Name)
            .ShouldBe(["Print Products", "Business", "Business Essentials"]);
        detail.PriceMin.ShouldBe(15m);
        detail.PriceMax.ShouldBe(100m);
    }
}

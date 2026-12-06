using System.Net;
using System.Net.Http.Json;
using ProductCatalog.Application.Categories;
using ProductCatalog.Application.Products;
using ProductCatalog.IntegrationTests.Fixtures;

namespace ProductCatalog.IntegrationTests.Api;

[Collection(SqlServerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CategoriesApiTests(SqlServerFixture fixture) : ApiTestBase(fixture)
{
    [Fact]
    public async Task PostCategory_Valid_Returns201WithLocation()
    {
        // Act
        var response = await Client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest("Signage", null), Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Created); // AC-1
        var created = await response.Content.ReadFromJsonAsync<CategoryResponse>(Ct);
        created.ShouldNotBeNull().Level.ShouldBe(1);
        response.Headers.Location!.AbsolutePath.ShouldBe($"/api/categories/{created.Id}");
    }

    [Fact]
    public async Task PostCategory_WithBlankName_Returns400WithValidationCode()
    {
        // Act
        var response = await Client.PostAsJsonAsync("/api/categories", new { name = "   " }, Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest); // AC-1
        var problem = await ReadProblemAsync(response);
        problem.Code.ShouldBe("validation");
        problem.Errors.ShouldNotBeNull().ShouldContainKey("name");
    }

    [Fact]
    public async Task PostCategory_DuplicateNameDifferentCase_Returns409()
    {
        // Arrange
        await CreateCategoryAsync("Signage");

        // Act
        var response = await Client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest("SIGNAGE", null), Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict); // AC-2
        (await ReadProblemAsync(response)).Code.ShouldBe("category.name_taken");
    }

    [Fact]
    public async Task PostCategory_UnderLevel10_Returns422()
    {
        // Arrange: creating the chain already proves a category can be created at level 10
        var chain = await CreateChainAsync(10);

        // Act
        var response = await Client.PostAsJsonAsync("/api/categories", new CreateCategoryRequest("Too deep", chain[^1].Id), Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity); // AC-5
        (await ReadProblemAsync(response)).Code.ShouldBe("category.max_depth_exceeded");
        chain[^1].Level.ShouldBe(10);
    }

    [Fact]
    public async Task PutCategoryParent_ToDescendant_Returns400()
    {
        // Arrange
        var chain = await CreateChainAsync(3);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/categories/{chain[0].Id}/parent", new MoveCategoryRequest(chain[2].Id), Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest); // AC-4
        (await ReadProblemAsync(response)).Code.ShouldBe("category.cycle");
    }

    [Fact]
    public async Task PutCategoryParent_ThatExceedsDepth_Returns422()
    {
        // Arrange: Signage > Banners has height 2, so under level 9 Banners would be at level 11
        var chain = await CreateChainAsync(9);
        var signage = await CreateCategoryAsync("Signage");
        await CreateCategoryAsync("Banners", signage.Id);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/categories/{signage.Id}/parent", new MoveCategoryRequest(chain[^1].Id), Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity); // AC-5
        (await ReadProblemAsync(response)).Code.ShouldBe("category.max_depth_exceeded");
    }

    [Fact]
    public async Task DeleteCategory_WithProducts_Returns409AndKeepsData()
    {
        // Arrange
        await SeedSampleCatalogAsync();
        var essentials = FindNode(await GetTreeAsync(), "Business Essentials");

        // Act
        var response = await Client.DeleteAsync($"/api/categories/{essentials.Id}", Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Conflict); // AC-6
        var problem = await ReadProblemAsync(response);
        problem.Code.ShouldBe("category.not_empty");
        problem.Detail.ShouldNotBeNull().ShouldContain("20 products");
        var products = await Client.GetFromJsonAsync<List<ProductSummary>>("/api/products", Ct);
        products.ShouldNotBeNull().Count.ShouldBe(100);
    }

    [Fact]
    public async Task DeleteCategory_Empty_Returns204()
    {
        // Arrange
        var signage = await CreateCategoryAsync("Signage");

        // Act
        var response = await Client.DeleteAsync($"/api/categories/{signage.Id}", Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent); // AC-6
        (await Client.GetAsync($"/api/categories/{signage.Id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetTree_ReturnsSeededHierarchyWithTotals()
    {
        // Arrange
        await SeedSampleCatalogAsync();

        // Act
        var response = await Client.GetAsync("/api/categories/tree", Ct);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK); // AC-9, AC-13
        var tree = await response.Content.ReadFromJsonAsync<List<CategoryNode>>(Ct);
        tree.ShouldNotBeNull().Select(r => r.Name).ShouldBe(["Print Products", "Tree Depth Demo"]);
        var root = tree[0];
        root.TotalProductCount.ShouldBe(80);
        root.Children.Select(c => (c.Name, c.Level, c.TotalProductCount))
            .ShouldBe([("Business", 2, 40), ("Publishing & Custom", 2, 40)]);
        FindNode(tree, "Specialty & Custom").ProductCount.ShouldBe(20);

        // AC-5: the demo branch reaches the maximum depth, with two products on every level
        tree[1].TotalProductCount.ShouldBe(20);
        var deepest = FindNode(tree, "Tree Depth Level 10");
        deepest.Level.ShouldBe(10);
        deepest.ProductCount.ShouldBe(2);
    }
}

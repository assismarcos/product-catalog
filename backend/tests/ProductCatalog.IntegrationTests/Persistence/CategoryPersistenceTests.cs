using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain;
using ProductCatalog.Infrastructure.Repositories;
using ProductCatalog.IntegrationTests.Fixtures;

namespace ProductCatalog.IntegrationTests.Persistence;

[Collection(SqlServerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CategoryPersistenceTests(SqlServerFixture fixture) : DatabaseTestBase(fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Migration_CreatesCaseInsensitiveUniqueNameIndex()
    {
        // Arrange
        await AddCategoryAsync("Business");
        await using var db = NewContext();
        db.Categories.Add(Category.Create("business", null, Now));

        // Act
        var error = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));

        // Assert
        error.InnerException.ShouldBeOfType<SqlException>().Number.ShouldBe(2601); // AC-2
    }

    [Fact]
    public async Task DeleteCategory_WithChild_IsRejectedByForeignKey()
    {
        // Arrange
        var parent = await AddCategoryAsync("Business");
        await AddCategoryAsync("Business Essentials", parent.Id);
        await using var db = NewContext();
        db.Categories.Remove((await db.Categories.FindAsync([parent.Id], Ct))!);

        // Act
        var error = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));

        // Assert
        error.InnerException.ShouldBeOfType<SqlException>().Number.ShouldBe(547); // AC-6
    }

    [Fact]
    public async Task DeleteCategory_WithProduct_IsRejectedByForeignKey()
    {
        // Arrange
        var category = await AddCategoryAsync("Business Essentials");
        await AddProductAsync("business-cards", "Business Cards", category.Id);
        await using var db = NewContext();
        db.Categories.Remove((await db.Categories.FindAsync([category.Id], Ct))!);

        // Act
        var error = await Should.ThrowAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));

        // Assert
        error.InnerException.ShouldBeOfType<SqlException>().Number.ShouldBe(547); // AC-6
    }

    [Fact]
    public async Task CategorySaveChanges_WhenNameTakenIgnoringCase_ReturnsNameTaken()
    {
        // Arrange
        await AddCategoryAsync("Business");
        await using var db = NewContext();
        var repository = new CategoryRepository(db);
        repository.Add(Category.Create("BUSINESS", null, Now));

        // Act
        var result = await repository.SaveChangesAsync(Ct);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("category.name_taken"); // AC-2
    }

    [Fact]
    public async Task CategorySaveChanges_WhenDeletingNonEmptyCategory_ReturnsNotEmptyWithCounts()
    {
        // Arrange
        var parent = await AddCategoryAsync("Business");
        await AddCategoryAsync("Business Essentials", parent.Id);
        await AddProductAsync("letterheads", "Letterheads", parent.Id);
        await using var db = NewContext();
        var repository = new CategoryRepository(db);
        repository.Remove((await repository.GetByIdAsync(parent.Id, Ct))!);

        // Act
        var result = await repository.SaveChangesAsync(Ct);

        // Assert
        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("category.not_empty"); // AC-6
        result.Error.Message.ShouldContain("1 subcategories and 1 products");
    }

    [Fact]
    public async Task NameExistsAsync_IgnoresCaseAndTheExceptedCategory()
    {
        // Arrange
        var business = await AddCategoryAsync("Business");
        await using var db = NewContext();
        var repository = new CategoryRepository(db);

        // Act and assert
        (await repository.NameExistsAsync(" business ", null, Ct)).ShouldBeTrue(); // AC-2
        (await repository.NameExistsAsync("Business", business.Id, Ct)).ShouldBeFalse(); // AC-3
        (await repository.NameExistsAsync("Signage", null, Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task CountProductsByCategoryAsync_ReturnsOwnProductsPerCategory()
    {
        // Arrange
        var business = await AddCategoryAsync("Business");
        var essentials = await AddCategoryAsync("Business Essentials", business.Id);
        await AddCategoryAsync("Marketing Materials", business.Id);
        await AddProductAsync("business-cards", "Business Cards", essentials.Id);
        await AddProductAsync("letterheads", "Letterheads", essentials.Id);
        await AddProductAsync("door-hangers", "Door Hangers", business.Id);
        await using var db = NewContext();
        var repository = new CategoryRepository(db);

        // Act
        var counts = await repository.CountProductsByCategoryAsync(Ct);

        // Assert
        counts.Count.ShouldBe(2); // AC-9
        counts[essentials.Id].ShouldBe(2);
        counts[business.Id].ShouldBe(1);
    }
}

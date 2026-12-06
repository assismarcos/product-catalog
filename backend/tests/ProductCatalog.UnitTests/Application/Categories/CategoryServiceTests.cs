using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using ProductCatalog.Application.Categories;
using ProductCatalog.Application.Common;
using ProductCatalog.Domain;

namespace ProductCatalog.UnitTests.Application.Categories;

public class CategoryServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 6, 15, 0, 0, TimeSpan.Zero);

    private readonly ICategoryRepository _repository = Substitute.For<ICategoryRepository>();
    private readonly FakeTimeProvider _clock = new(Now);
    private readonly CategoryService _service;

    public CategoryServiceTests()
    {
        _service = new CategoryService(_repository, _clock);
        _repository.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(Result.Success());
        _repository.CountProductsByCategoryAsync(Arg.Any<CancellationToken>()).Returns(new Dictionary<int, int>());
        GivenCategories();
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CreateAsync_WhenNameExistsWithDifferentCase_ReturnsNameTaken()
    {
        // Arrange
        GivenCategories(CategoryWithId(1, "Business", null));
        _repository.NameExistsAsync("business", null, Arg.Any<CancellationToken>()).Returns(true);

        // Act
        var result = await _service.CreateAsync(new CreateCategoryRequest(" business ", null), Ct);

        // Assert
        result.Error!.Code.ShouldBe("category.name_taken"); // AC-2
        _repository.DidNotReceive().Add(Arg.Any<Category>());
    }

    [Fact]
    public async Task CreateAsync_UnderMissingParent_ReturnsNotFound()
    {
        // Act
        var result = await _service.CreateAsync(new CreateCategoryRequest("Signage", 99), Ct);

        // Assert
        result.Error!.Code.ShouldBe("category.not_found"); // AC-1
    }

    [Fact]
    public async Task CreateAsync_UnderLevel9Parent_SavesAtLevel10()
    {
        // Arrange
        GivenCategories(Chain(9));

        // Act
        var result = await _service.CreateAsync(new CreateCategoryRequest("Deepest", 9), Ct);

        // Assert
        result.Value.Level.ShouldBe(10); // AC-5
        result.Value.ParentId.ShouldBe(9);
        _repository.Received(1).Add(Arg.Is<Category>(c => c.Name == "Deepest" && c.CreatedAt == Now));
        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CreateAsync_UnderLevel10Parent_ReturnsMaxDepthExceeded()
    {
        // Arrange
        GivenCategories(Chain(10));

        // Act
        var result = await _service.CreateAsync(new CreateCategoryRequest("Too deep", 10), Ct);

        // Assert
        result.Error!.Code.ShouldBe("category.max_depth_exceeded"); // AC-5
        result.Error.Type.ShouldBe(ErrorType.RuleViolation);
        result.Error.Message.ShouldContain("level 11");
        _repository.DidNotReceive().Add(Arg.Any<Category>());
    }

    [Fact]
    public async Task CreateAsync_WithBlankName_ReturnsValidation()
    {
        // Act
        var result = await _service.CreateAsync(new CreateCategoryRequest("   ", null), Ct);

        // Assert
        result.Error!.Code.ShouldBe("validation"); // AC-1
    }

    [Fact]
    public async Task RenameAsync_ToNameOfAnotherCategory_ReturnsNameTaken()
    {
        // Arrange
        GivenCategories(CategoryWithId(1, "Business", null), CategoryWithId(2, "Marketing", null));
        _repository.NameExistsAsync("Business", 2, Arg.Any<CancellationToken>()).Returns(true);

        // Act
        var result = await _service.RenameAsync(2, new RenameCategoryRequest("Business"), Ct);

        // Assert
        result.Error!.Code.ShouldBe("category.name_taken"); // AC-3
        await _repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RenameAsync_WithNewName_SavesAndReturnsIt()
    {
        // Arrange
        GivenCategories(Chain(2));

        // Act
        var result = await _service.RenameAsync(2, new RenameCategoryRequest("Signs & Banners"), Ct);

        // Assert
        result.Value.ShouldBe(new CategoryResponse(2, "Signs & Banners", 1, 2)); // AC-3
        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MoveAsync_IntoDescendant_ReturnsCycle()
    {
        // Arrange
        GivenCategories(Chain(3));

        // Act
        var result = await _service.MoveAsync(1, new MoveCategoryRequest(3), Ct);

        // Assert
        result.Error!.Code.ShouldBe("category.cycle"); // AC-4
        result.Error.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public async Task MoveAsync_WhenSubtreeWouldPassLevel10_ReturnsMaxDepthExceeded()
    {
        // Arrange: moving the two-level subtree 100 > 101 under level 9 would put 101 at level 11
        GivenCategories([.. Chain(9), CategoryWithId(100, "Signage", null), CategoryWithId(101, "Banners", 100)]);

        // Act
        var result = await _service.MoveAsync(100, new MoveCategoryRequest(9), Ct);

        // Assert
        result.Error!.Code.ShouldBe("category.max_depth_exceeded"); // AC-5
        result.Error.Message.ShouldContain("level 11");
        await _repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MoveAsync_ToValidParent_SavesTheNewParent()
    {
        // Arrange
        var signage = CategoryWithId(100, "Signage", null);
        GivenCategories([.. Chain(8), signage, CategoryWithId(101, "Banners", 100)]);
        _clock.Advance(TimeSpan.FromMinutes(5));

        // Act
        var result = await _service.MoveAsync(100, new MoveCategoryRequest(8), Ct);

        // Assert
        result.Value.ShouldBe(new CategoryResponse(100, "Signage", 8, 9)); // AC-4, AC-5
        signage.ParentId.ShouldBe(8);
        signage.UpdatedAt.ShouldBe(Now.AddMinutes(5));
        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MoveAsync_ToCurrentParent_ReturnsOkWithoutSaving()
    {
        // Arrange
        GivenCategories(Chain(3));

        // Act
        var result = await _service.MoveAsync(3, new MoveCategoryRequest(2), Ct);

        // Assert
        result.Value.ShouldBe(new CategoryResponse(3, "Level 3", 2, 3)); // AC-4
        await _repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task MoveAsync_ToMissingParent_ReturnsNotFound()
    {
        // Arrange
        GivenCategories(Chain(2));

        // Act
        var result = await _service.MoveAsync(2, new MoveCategoryRequest(99), Ct);

        // Assert
        result.Error!.Code.ShouldBe("category.not_found"); // AC-4
    }

    [Fact]
    public async Task DeleteAsync_WhenHasChildrenOrProducts_ReturnsNotEmptyWithCounts()
    {
        // Arrange
        GivenCategories(CategoryWithId(1, "Business", null), CategoryWithId(2, "Business Essentials", 1));
        _repository.CountProductsByCategoryAsync(Arg.Any<CancellationToken>()).Returns(new Dictionary<int, int> { [1] = 3 });

        // Act
        var result = await _service.DeleteAsync(1, Ct);

        // Assert
        result.Error!.Code.ShouldBe("category.not_empty"); // AC-6
        result.Error.Message.ShouldContain("1 subcategories and 3 products");
        _repository.DidNotReceive().Remove(Arg.Any<Category>());
    }

    [Fact]
    public async Task DeleteAsync_WhenEmpty_RemovesAndSaves()
    {
        // Arrange
        var signage = CategoryWithId(1, "Signage", null);
        GivenCategories(signage);

        // Act
        var result = await _service.DeleteAsync(1, Ct);

        // Assert
        result.IsSuccess.ShouldBeTrue(); // AC-6
        _repository.Received(1).Remove(signage);
        await _repository.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetAsync_WhenMissing_ReturnsNotFound()
    {
        // Act
        var result = await _service.GetAsync(42, Ct);

        // Assert
        result.Error!.Code.ShouldBe("category.not_found");
    }

    [Fact]
    public async Task GetTreeAsync_ComputesTotalProductCountIncludingDescendants()
    {
        // Arrange: the seed shape, Print Products (1) > Business (2) > { 3, 4 } and > Publishing (5) > { 6, 7 }
        GivenCategories(
            CategoryWithId(1, "Print Products", null),
            CategoryWithId(2, "Business", 1),
            CategoryWithId(3, "Business Essentials", 2),
            CategoryWithId(4, "Marketing Materials", 2),
            CategoryWithId(5, "Publishing & Custom", 1),
            CategoryWithId(6, "Publishing & Stationery", 5),
            CategoryWithId(7, "Specialty & Custom", 5));
        _repository.CountProductsByCategoryAsync(Arg.Any<CancellationToken>())
            .Returns(new Dictionary<int, int> { [3] = 3, [4] = 3, [6] = 3, [7] = 2 });

        // Act
        var tree = await _service.GetTreeAsync(Ct);

        // Assert
        var root = tree.ShouldHaveSingleItem();
        root.ProductCount.ShouldBe(0); // AC-9
        root.TotalProductCount.ShouldBe(11);
        root.Level.ShouldBe(1);
        var business = root.Children.Single(c => c.Name == "Business");
        business.TotalProductCount.ShouldBe(6);
        business.Level.ShouldBe(2);
        business.Children.Single(c => c.Id == 3).ProductCount.ShouldBe(3);
    }

    [Fact]
    public async Task GetTreeAsync_OrdersSiblingsByName()
    {
        // Arrange
        GivenCategories(
            CategoryWithId(1, "Signage", null),
            CategoryWithId(2, "Apparel", null),
            CategoryWithId(3, "Yard Signs", 1),
            CategoryWithId(4, "Banners", 1));

        // Act
        var tree = await _service.GetTreeAsync(Ct);

        // Assert
        tree.Select(c => c.Name).ShouldBe(["Apparel", "Signage"]); // AC-9
        tree[1].Children.Select(c => c.Name).ShouldBe(["Banners", "Yard Signs"]);
    }

    // Ids 1..length, each one the child of the previous: "Level n" is at level n.
    private static Category[] Chain(int length) =>
        [.. Enumerable.Range(1, length).Select(i => CategoryWithId(i, $"Level {i}", i == 1 ? null : i - 1))];

    // Ids are generated by the database and have a private setter; tests need fixed ids to build trees.
    private static Category CategoryWithId(int id, string name, int? parentId)
    {
        var category = Category.Create(name, parentId, Now);
        typeof(Category).GetProperty(nameof(Category.Id))!.SetValue(category, id);
        return category;
    }

    private void GivenCategories(params Category[] categories)
    {
        _repository.GetAllAsync(Arg.Any<CancellationToken>()).Returns(categories);
        _repository.GetByIdAsync(Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(call => categories.SingleOrDefault(c => c.Id == call.Arg<int>()));
    }
}

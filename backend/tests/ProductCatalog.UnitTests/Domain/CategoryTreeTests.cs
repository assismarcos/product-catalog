using ProductCatalog.Domain;

namespace ProductCatalog.UnitTests.Domain;

public class CategoryTreeTests
{
    [Fact]
    public void Level_OfTopLevelCategory_IsOne()
    {
        // Arrange
        var tree = Chain(3);

        // Act and assert
        tree.Level(1).ShouldBe(1); // AC-5
        tree.Level(3).ShouldBe(3);
    }

    [Fact]
    public void Height_CountsTheCategoryAndTheLevelsBelowIt()
    {
        // Arrange
        var tree = SampleCatalog();

        // Act and assert
        tree.Height(1).ShouldBe(3);
        tree.Height(3).ShouldBe(1);
    }

    [Fact]
    public void CanAddChild_WhenParentIsAtLevel9_ReturnsOk()
    {
        // Arrange
        var tree = Chain(9);

        // Act
        var check = tree.CanAddChild(9);

        // Assert
        check.ShouldBe(TreeCheck.Ok); // AC-5
    }

    [Fact]
    public void CanAddChild_WhenParentIsAtLevel10_ReturnsMaxDepthExceeded()
    {
        // Arrange
        var tree = Chain(10);

        // Act
        var check = tree.CanAddChild(10);

        // Assert
        check.ShouldBe(TreeCheck.MaxDepthExceeded); // AC-5
    }

    [Fact]
    public void CanMove_WhenDeepestNodeEndsAtLevel10_ReturnsOk()
    {
        // Arrange: a two-level subtree (100 > 101) moved under level 8 ends at level 10
        var tree = CategoryTree.From(ChainNodes(8).Concat([(100, null), (101, 100)]));

        // Act
        var check = tree.CanMove(100, 8);

        // Assert
        check.ShouldBe(TreeCheck.Ok); // AC-5
    }

    [Fact]
    public void CanMove_WhenSubtreeWouldReachLevel11_ReturnsMaxDepthExceeded()
    {
        // Arrange: the same subtree moved under level 9 would put 101 at level 11
        var tree = CategoryTree.From(ChainNodes(9).Concat([(100, null), (101, 100)]));

        // Act
        var check = tree.CanMove(100, 9);

        // Assert
        check.ShouldBe(TreeCheck.MaxDepthExceeded); // AC-5
    }

    [Fact]
    public void CanMove_UnderItself_ReturnsCycle()
    {
        // Arrange
        var tree = Chain(3);

        // Act
        var check = tree.CanMove(2, 2);

        // Assert
        check.ShouldBe(TreeCheck.Cycle); // AC-4
    }

    [Fact]
    public void CanMove_UnderOwnDescendant_ReturnsCycle()
    {
        // Arrange
        var tree = Chain(4);

        // Act
        var check = tree.CanMove(2, 4);

        // Assert
        check.ShouldBe(TreeCheck.Cycle); // AC-4
    }

    [Fact]
    public void CanMove_ToTopLevel_ReturnsOk()
    {
        // Arrange
        var tree = Chain(4);

        // Act
        var check = tree.CanMove(3, null);

        // Assert
        check.ShouldBe(TreeCheck.Ok); // AC-4
    }

    [Fact]
    public void Descendants_ReturnsWholeSubtree()
    {
        // Arrange
        var tree = SampleCatalog();

        // Act and assert
        tree.Descendants(1).ShouldBe([2, 3, 4, 5, 6, 7], ignoreOrder: true); // AC-10
        tree.Descendants(2).ShouldBe([3, 4], ignoreOrder: true);
        tree.Descendants(3).ShouldBeEmpty();
    }

    [Fact]
    public void IsDescendant_IsTrueOnlyForCategoriesBelow()
    {
        // Arrange
        var tree = SampleCatalog();

        // Act and assert
        tree.IsDescendant(3, of: 1).ShouldBeTrue();
        tree.IsDescendant(1, of: 3).ShouldBeFalse();
        tree.IsDescendant(3, of: 3).ShouldBeFalse();
        tree.IsDescendant(6, of: 2).ShouldBeFalse();
    }

    [Fact]
    public void Path_ReturnsAncestorsFromRoot()
    {
        // Arrange
        var tree = SampleCatalog();

        // Act
        var path = tree.Path(3);

        // Assert
        path.ShouldBe([1, 2, 3]); // AC-11
    }

    [Fact]
    public void Children_OfNull_ReturnsTopLevelCategories()
    {
        // Arrange
        var tree = SampleCatalog();

        // Act and assert
        tree.Children(null).ShouldBe([1]);
        tree.Children(2).ShouldBe([3, 4], ignoreOrder: true);
        tree.Contains(7).ShouldBeTrue();
        tree.Contains(8).ShouldBeFalse();
    }

    [Fact]
    public void Level_OfUnknownCategory_ThrowsArgumentException()
    {
        // Arrange
        var tree = SampleCatalog();

        // Act and assert
        Should.Throw<ArgumentException>(() => tree.Level(99));
        Should.Throw<ArgumentException>(() => tree.Height(99));
    }

    [Fact]
    public void From_Categories_UsesTheirIdsAndParents()
    {
        // Arrange
        var categories = new[] { Category.Create("Print Products", null, Now) };

        // Act
        var tree = CategoryTree.From(categories);

        // Assert
        tree.Children(null).ShouldBe([0]);
    }

    private static DateTimeOffset Now => new(2026, 12, 6, 15, 0, 0, TimeSpan.Zero);

    // Ids 1..length, each one the child of the previous: id n is at level n.
    private static IEnumerable<(int Id, int? ParentId)> ChainNodes(int length) =>
        Enumerable.Range(1, length).Select(i => (i, i == 1 ? (int?)null : i - 1));

    private static CategoryTree Chain(int length) => CategoryTree.From(ChainNodes(length));

    // The seed: Print Products (1) > Business (2) > { 3, 4 }; Print Products > Publishing & Custom (5) > { 6, 7 }.
    private static CategoryTree SampleCatalog() =>
        CategoryTree.From([(1, null), (2, 1), (3, 2), (4, 2), (5, 1), (6, 5), (7, 5)]);
}

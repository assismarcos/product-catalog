using ProductCatalog.Domain;

namespace ProductCatalog.UnitTests.Domain;

public class CategoryTests
{
    private static DateTimeOffset Now => new(2026, 12, 6, 15, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_TrimsName()
    {
        // Act
        var category = Category.Create("  Signage  ", 1, Now);

        // Assert
        category.Name.ShouldBe("Signage"); // AC-1
        category.ParentId.ShouldBe(1);
        category.CreatedAt.ShouldBe(Now);
        category.UpdatedAt.ShouldBe(Now);
    }

    [Fact]
    public void Create_WithNameLongerThanMaxLength_ThrowsDomainException()
    {
        // Arrange
        var name = new string('a', Category.NameMaxLength + 1);

        // Act and assert
        Should.Throw<DomainException>(() => Category.Create(name, null, Now)); // AC-1
    }

    [Fact]
    public void Rename_WithBlankName_ThrowsDomainException()
    {
        // Arrange
        var category = Category.Create("Signage", null, Now);

        // Act and assert
        Should.Throw<DomainException>(() => category.Rename("   ", Now.AddMinutes(1))); // AC-3
    }

    [Fact]
    public void Rename_ChangesNameAndUpdatedAt()
    {
        // Arrange
        var category = Category.Create("Signage", null, Now);
        var later = Now.AddMinutes(5);

        // Act
        category.Rename(" Signs & Banners ", later);

        // Assert
        category.Name.ShouldBe("Signs & Banners"); // AC-3
        category.UpdatedAt.ShouldBe(later);
        category.CreatedAt.ShouldBe(Now);
    }

    [Fact]
    public void MoveTo_ChangesParentAndUpdatedAt()
    {
        // Arrange
        var category = Category.Create("Signage", 1, Now);
        var later = Now.AddMinutes(5);

        // Act
        category.MoveTo(null, later);

        // Assert
        category.ParentId.ShouldBeNull(); // AC-4
        category.UpdatedAt.ShouldBe(later);
    }
}

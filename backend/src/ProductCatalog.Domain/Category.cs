namespace ProductCatalog.Domain;

public sealed class Category
{
    public const int NameMaxLength = 100;

    private Category()
    {
    }

    public int Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public int? ParentId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Category Create(string name, int? parentId, DateTimeOffset now) =>
        throw new NotImplementedException();

    public void Rename(string name, DateTimeOffset now) => throw new NotImplementedException();

    // Tree rules (cycle, depth) are checked by CategoryTree before this is called (ADR-0004).
    public void MoveTo(int? parentId, DateTimeOffset now) => throw new NotImplementedException();
}

namespace ProductCatalog.Domain;

// ADR-0004: adjacency list checked in memory; the only place that knows the maximum depth.
public sealed class CategoryTree
{
    public const int MaxDepth = 10;

    private CategoryTree()
    {
    }

    public static CategoryTree From(IEnumerable<(int Id, int? ParentId)> nodes) =>
        throw new NotImplementedException();

    public static CategoryTree From(IEnumerable<Category> categories) =>
        throw new NotImplementedException();

    public bool Contains(int id) => throw new NotImplementedException();

    public IReadOnlyList<int> Children(int? parentId) => throw new NotImplementedException();

    public int Level(int id) => throw new NotImplementedException();

    public int Height(int id) => throw new NotImplementedException();

    public IReadOnlyList<int> Descendants(int id) => throw new NotImplementedException();

    public bool IsDescendant(int id, int of) => throw new NotImplementedException();

    public IReadOnlyList<int> Path(int id) => throw new NotImplementedException();

    public TreeCheck CanAddChild(int? parentId) => throw new NotImplementedException();

    public TreeCheck CanMove(int id, int? newParentId) => throw new NotImplementedException();
}

namespace ProductCatalog.Domain;

// ADR-0004: adjacency list checked in memory; the only place that knows the maximum depth.
public sealed class CategoryTree
{
    public const int MaxDepth = 10;

    private readonly Dictionary<int, int?> _parents;
    private readonly Dictionary<int, List<int>> _children = [];
    private readonly List<int> _roots = [];

    private CategoryTree(IEnumerable<(int Id, int? ParentId)> nodes)
    {
        _parents = nodes.ToDictionary(n => n.Id, n => n.ParentId);
        foreach (var (id, parentId) in _parents)
        {
            if (parentId is int parent)
            {
                ChildrenOf(parent).Add(id);
            }
            else
            {
                _roots.Add(id);
            }
        }
    }

    public static CategoryTree From(IEnumerable<(int Id, int? ParentId)> nodes) => new(nodes);

    public static CategoryTree From(IEnumerable<Category> categories) =>
        new(categories.Select(c => (c.Id, c.ParentId)));

    public bool Contains(int id) => _parents.ContainsKey(id);

    public IReadOnlyList<int> Children(int? parentId) =>
        parentId is int id ? _children.GetValueOrDefault(id) ?? [] : _roots;

    public int Level(int id) => Path(id).Count;

    public int Height(int id)
    {
        EnsureKnown(id);
        return HeightOf(id);
    }

    public IReadOnlyList<int> Descendants(int id)
    {
        EnsureKnown(id);
        var result = new List<int>();
        var pending = new Stack<int>(Children(id));
        while (pending.TryPop(out var current))
        {
            result.Add(current);
            foreach (var child in Children(current))
            {
                pending.Push(child);
            }
        }

        return result;
    }

    public bool IsDescendant(int id, int of) => Path(id).SkipLast(1).Contains(of);

    public IReadOnlyList<int> Path(int id)
    {
        EnsureKnown(id);
        var path = new List<int>();
        int? current = id;
        while (current is int node && _parents.ContainsKey(node))
        {
            // Bad data must not hang the request: a valid path never has more nodes than the tree.
            if (path.Count == _parents.Count)
            {
                throw new InvalidOperationException($"The category tree has a cycle at category {id}.");
            }

            path.Add(node);
            current = _parents[node];
        }

        path.Reverse();
        return path;
    }

    public TreeCheck CanAddChild(int? parentId) =>
        LevelOf(parentId) + 1 <= MaxDepth ? TreeCheck.Ok : TreeCheck.MaxDepthExceeded;

    public TreeCheck CanMove(int id, int? newParentId)
    {
        if (newParentId is int parent && (parent == id || IsDescendant(parent, of: id)))
        {
            return TreeCheck.Cycle;
        }

        // The deepest node of the moved subtree ends at level(newParent) + height(subtree).
        return LevelOf(newParentId) + Height(id) <= MaxDepth ? TreeCheck.Ok : TreeCheck.MaxDepthExceeded;
    }

    private int LevelOf(int? id) => id is int node ? Level(node) : 0;

    private int HeightOf(int id) => 1 + Children(id).Select(HeightOf).DefaultIfEmpty(0).Max();

    private List<int> ChildrenOf(int parent)
    {
        if (!_children.TryGetValue(parent, out var children))
        {
            children = [];
            _children[parent] = children;
        }

        return children;
    }

    private void EnsureKnown(int id)
    {
        if (!_parents.ContainsKey(id))
        {
            throw new ArgumentException($"Category {id} is not in the tree.", nameof(id));
        }
    }
}

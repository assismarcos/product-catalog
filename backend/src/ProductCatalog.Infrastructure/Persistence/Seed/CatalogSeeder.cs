using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain;

namespace ProductCatalog.Infrastructure.Persistence.Seed;

// Loads the sample JSON from the brief into an empty database (DD-04 §3).
public sealed class CatalogSeeder(CatalogDbContext db, TimeProvider clock)
{
    private const string ResourceName = "catalog-seed.json";

    private readonly CatalogDbContext _db = db;
    private readonly TimeProvider _clock = clock;

    public async Task SeedAsync(CancellationToken ct)
    {
        if (await _db.Categories.AnyAsync(ct))
        {
            return;
        }

        // The file lists the top-level categories: the brief's catalog first, then the depth-limit demo (DD-04 §3).
        var roots = await ReadSeedAsync(ct);
        var now = _clock.GetUtcNow();
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        foreach (var root in roots)
        {
            await AddCategoryAsync(root, parentId: null, now, ct);
        }

        await transaction.CommitAsync(ct);
    }

    // A node with children is a category; a node without them is a product of the enclosing category.
    // Each category is saved before its children so they can reference its generated id.
    private async Task AddCategoryAsync(SeedNode node, int? parentId, DateTimeOffset now, CancellationToken ct)
    {
        var category = Category.Create(node.Name, parentId, now);
        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);

        foreach (var child in node.Children ?? [])
        {
            if (child.Children is not null)
            {
                await AddCategoryAsync(child, category.Id, now, ct);
                continue;
            }

            var (priceMin, priceMax) = PriceRangeParser.Parse(child.PriceRange ?? string.Empty);
            var details = new ProductDetails(child.Id ?? string.Empty, child.Name, child.Description, priceMin, priceMax, child.Image);
            _db.Products.Add(Product.Create(details, category.Id, now));
        }

        await _db.SaveChangesAsync(ct);
    }

    private static async Task<IReadOnlyList<SeedNode>> ReadSeedAsync(CancellationToken ct)
    {
        await using var stream = typeof(CatalogSeeder).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' was not found.");
        return await JsonSerializer.DeserializeAsync<List<SeedNode>>(stream, JsonSerializerOptions.Web, ct)
            ?? throw new InvalidOperationException($"Embedded resource '{ResourceName}' is empty.");
    }

    private sealed record SeedNode(
        string Name,
        IReadOnlyList<SeedNode>? Children,
        string? Id,
        string? Description,
        string? PriceRange,
        string? Image);
}

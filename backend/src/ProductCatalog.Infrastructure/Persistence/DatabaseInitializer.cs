using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ProductCatalog.Infrastructure.Persistence.Seed;

namespace ProductCatalog.Infrastructure.Persistence;

// Called once at startup in Development (T12): apply migrations, then seed an empty database.
public sealed class DatabaseInitializer(CatalogDbContext db, CatalogSeeder seeder, ILogger<DatabaseInitializer> logger)
{
    private readonly CatalogDbContext _db = db;
    private readonly CatalogSeeder _seeder = seeder;
    private readonly ILogger<DatabaseInitializer> _logger = logger;

    public async Task InitializeAsync(CancellationToken ct)
    {
        _logger.LogInformation("Applying database migrations");
        await _db.Database.MigrateAsync(ct);
        await _seeder.SeedAsync(ct);
    }
}

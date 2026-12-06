using Microsoft.EntityFrameworkCore;
using ProductCatalog.Domain;
using ProductCatalog.Infrastructure.Persistence.Configurations;

namespace ProductCatalog.Infrastructure.Persistence;

public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<Category> Categories => Set<Category>();

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogDbContext).Assembly);

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Properties<DateTimeOffset>()
            .HaveConversion<UtcDateTimeConverter>()
            .HaveColumnType("datetime2(0)");
}

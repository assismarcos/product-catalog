using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace ProductCatalog.IntegrationTests.Fixtures;

// The real API host pointed at the test container. Startup migration and seed are off: the fixture
// already migrated, and each test creates (or seeds) the data it needs (DD-04 §6).
public sealed class CatalogApiFactory(SqlServerFixture database) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Catalog", database.ConnectionString);
        builder.UseSetting("Database:InitializeOnStartup", "false");
    }
}

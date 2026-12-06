using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using ProductCatalog.Api.Http;
using ProductCatalog.Application;
using ProductCatalog.Infrastructure;
using ProductCatalog.Infrastructure.Persistence;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Field errors use the JSON property names ("name", not "Name") so the UI can match them to its form fields.
builder.Services
    .AddControllers(options => options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()))
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = ValidationProblemResponse.Create);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Catalog")
    ?? throw new InvalidOperationException("Connection string 'ConnectionStrings:Catalog' is not configured."));
builder.Services.AddHealthChecks().AddDbContextCheck<CatalogDbContext>();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    // DD-04 §2: the demo database is created and seeded on first start; tests turn this off.
    if (app.Configuration.GetValue("Database:InitializeOnStartup", defaultValue: true))
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(app.Lifetime.ApplicationStopping);
    }
}

app.MapControllers();
app.MapHealthChecks("/health");

await app.RunAsync();

public partial class Program;

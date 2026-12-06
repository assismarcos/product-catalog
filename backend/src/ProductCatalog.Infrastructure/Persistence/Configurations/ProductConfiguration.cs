using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductCatalog.Domain;

namespace ProductCatalog.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products", table =>
            table.HasCheckConstraint("CK_Products_Price", "[PriceMin] >= 0 AND [PriceMax] >= [PriceMin]"));

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Slug).HasMaxLength(Product.SlugMaxLength).IsRequired();
        builder.Property(p => p.Name).HasMaxLength(Product.NameMaxLength).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(Product.DescriptionMaxLength);
        builder.Property(p => p.ImageUrl).HasMaxLength(Product.ImageUrlMaxLength);
        builder.Property(p => p.PriceMin).HasPrecision(10, 2);
        builder.Property(p => p.PriceMax).HasPrecision(10, 2);
        builder.HasIndex(p => p.Slug).IsUnique().HasDatabaseName("UX_Products_Slug");

        // No cascade: a category with products cannot be deleted (AC-6).
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Products_Category");
        builder.HasIndex(p => p.CategoryId).IncludeProperties(p => p.Name).HasDatabaseName("IX_Products_CategoryId");
    }
}

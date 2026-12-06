using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductCatalog.Domain;

namespace ProductCatalog.Infrastructure.Persistence.Configurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories", table =>
            table.HasCheckConstraint("CK_Categories_NotOwnParent", "[ParentId] IS NULL OR [ParentId] <> [Id]"));

        builder.HasKey(c => c.Id);

        // Explicit case-insensitive collation: the unique index then rejects "business" after "Business" (AC-2).
        builder.Property(c => c.Name)
            .HasMaxLength(Category.NameMaxLength)
            .UseCollation("SQL_Latin1_General_CP1_CI_AS")
            .IsRequired();
        builder.HasIndex(c => c.Name).IsUnique().HasDatabaseName("UX_Categories_Name");

        // No cascade: a category with children cannot be deleted (AC-6).
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(c => c.ParentId)
            .OnDelete(DeleteBehavior.NoAction)
            .HasConstraintName("FK_Categories_Parent");
        builder.HasIndex(c => c.ParentId).HasDatabaseName("IX_Categories_ParentId");
    }
}

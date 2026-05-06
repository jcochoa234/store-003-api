using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;

namespace Store003Api.Infrastructure.Persistence.Configurations;

public class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> builder)
    {
        builder.ToTable("brands");

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(b => b.Name).IsRequired().HasMaxLength(150).HasColumnName("name");
        builder.Property(b => b.Slug).IsRequired().HasMaxLength(150).HasColumnName("slug");
        builder.Property(b => b.Description).HasMaxLength(500).HasColumnName("description");

        builder.HasIndex(b => b.Name).IsUnique().HasDatabaseName("ix_brands_name");
        builder.HasIndex(b => b.Slug).IsUnique().HasDatabaseName("ix_brands_slug");

        builder.Property(b => b.CreatedAt)
               .HasColumnName("created_at")
               .HasColumnType("timestamp with time zone")
               .IsRequired();

        builder.Property(b => b.UpdatedAt)
               .HasColumnName("updated_at")
               .HasColumnType("timestamp with time zone");

        builder.Property(b => b.Status)
               .HasColumnName("status")
               .IsRequired();

        builder.HasMany(b => b.Products)
               .WithOne(p => p.Brand)
               .HasForeignKey(p => p.BrandId)
               .OnDelete(DeleteBehavior.SetNull);

        builder.HasQueryFilter(b => b.Status != StatusDataPolicy.Deleted);
    }
}

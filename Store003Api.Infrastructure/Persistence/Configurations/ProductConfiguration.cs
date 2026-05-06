using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;

namespace Store003Api.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products");

        builder.HasKey(p => p.Id);
        
        builder.Property(p => p.Id)
               .HasColumnName("id")
               .HasColumnType("uuid");

        builder.Property(p => p.Name).IsRequired().HasMaxLength(150).HasColumnName("name");
        builder.Property(p => p.Price).HasPrecision(18, 2).HasColumnName("price");
        builder.Property(p => p.CategoryId).HasColumnName("category_id");

        // Base entity mappings
        builder.Property(p => p.CreatedAt)
               .HasColumnName("created_at")
               .HasColumnType("timestamp with time zone")
               .IsRequired();

        builder.Property(p => p.UpdatedAt)
               .HasColumnName("updated_at")
               .HasColumnType("timestamp with time zone");

        builder.Property(p => p.Status)
               .HasColumnName("status")
               .IsRequired();
        
        builder.Property(p => p.BrandId).HasColumnName("brand_id").IsRequired(false);
        builder.HasIndex(p => p.BrandId).HasDatabaseName("ix_products_brand_id");

        builder.HasOne(p => p.Category)
               .WithMany(c => c.Products)
               .HasForeignKey(p => p.CategoryId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Brand)
               .WithMany(b => b.Products)
               .HasForeignKey(p => p.BrandId)
               .OnDelete(DeleteBehavior.SetNull);

        builder.HasQueryFilter(p => p.Status != StatusDataPolicy.Deleted);
    }
}

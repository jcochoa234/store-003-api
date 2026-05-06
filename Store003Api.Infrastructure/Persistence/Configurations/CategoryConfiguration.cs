using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Store003Api.Domain.Entities;
using Store003Api.Domain.Enums;

namespace Store003Api.Infrastructure.Persistence.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(c => c.Name).IsRequired().HasMaxLength(150).HasColumnName("name");
        builder.Property(c => c.Description).HasMaxLength(500).HasColumnName("description");

        // Base entity mappings
        builder.Property(c => c.CreatedAt)
               .HasColumnName("created_at")
               .HasColumnType("timestamp with time zone")
               .IsRequired();

        builder.Property(c => c.UpdatedAt)
               .HasColumnName("updated_at")
               .HasColumnType("timestamp with time zone");

        builder.Property(c => c.Status)
               .HasColumnName("status")
               .IsRequired();

        builder.HasMany(c => c.Products)
               .WithOne(p => p.Category)
               .HasForeignKey(p => p.CategoryId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasQueryFilter(c => c.Status != StatusDataPolicy.Deleted);
    }
}

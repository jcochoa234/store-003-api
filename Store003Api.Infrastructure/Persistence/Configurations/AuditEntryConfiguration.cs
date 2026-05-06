using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Store003Api.Domain.Entities;

namespace Store003Api.Infrastructure.Persistence.Configurations;

public class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("audit_entries");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id").HasColumnType("uuid");
        builder.Property(a => a.EntityName).IsRequired().HasColumnName("entity_name").HasColumnType("text");
        builder.Property(a => a.Action).IsRequired().HasColumnName("action").HasColumnType("text");
        builder.Property(a => a.Timestamp).HasColumnName("timestamp").HasColumnType("timestamp with time zone");
        builder.Property(a => a.PrimaryKey).HasColumnName("primary_key").HasColumnType("text");
        builder.Property(a => a.OldValues).HasColumnName("old_values").HasColumnType("text");
        builder.Property(a => a.NewValues).HasColumnName("new_values").HasColumnType("text");
        builder.Property(a => a.ChangedById).HasColumnName("changed_by_id").HasColumnType("text");
        builder.Property(a => a.ChangedBy).HasColumnName("changed_by").HasColumnType("text");
        builder.Property(a => a.AffectedColumns).HasColumnName("affected_columns").HasColumnType("text");
    }
}

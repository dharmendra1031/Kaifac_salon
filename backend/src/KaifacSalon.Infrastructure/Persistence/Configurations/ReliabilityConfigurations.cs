using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal sealed class DocumentSequenceConfiguration : IEntityTypeConfiguration<DocumentSequence>
{
    public void Configure(EntityTypeBuilder<DocumentSequence> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => new { x.ScopeType, x.ScopeId, x.DocumentType }).IsUnique();
        builder.Property(x => x.ScopeType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.DocumentType).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Prefix).HasMaxLength(30).IsRequired();
        builder.Property(x => x.ResetPolicy).HasMaxLength(30).IsRequired();
        builder.HasOne(x => x.Salon)
            .WithMany()
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(x => new { x.SalonId, x.BranchId, x.CreatedAtUtc });
        builder.HasIndex(x => new { x.EntityName, x.EntityId });
        builder.Property(x => x.Action).HasMaxLength(100).IsRequired();
        builder.Property(x => x.EntityName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.EntityId).HasMaxLength(100);
        builder.Property(x => x.MetadataJson).HasColumnType("nvarchar(max)");
        builder.Property(x => x.IpAddress).HasMaxLength(64);
    }
}

internal sealed class SettingChangeHistoryConfiguration : IEntityTypeConfiguration<SettingChangeHistory>
{
    public void Configure(EntityTypeBuilder<SettingChangeHistory> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(x => new { x.SalonId, x.BranchId, x.CreatedAtUtc });
        builder.Property(x => x.SettingKey).HasMaxLength(160).IsRequired();
        builder.Property(x => x.OldValueJson).HasColumnType("nvarchar(max)");
        builder.Property(x => x.NewValueJson).HasColumnType("nvarchar(max)");
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.Property(x => x.IpAddress).HasMaxLength(64);
    }
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(x => new { x.ProcessedAtUtc, x.AvailableAtUtc });
        builder.Property(x => x.MessageType).HasMaxLength(160).IsRequired();
        builder.Property(x => x.PayloadJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(x => x.LastError).HasColumnType("nvarchar(max)");
    }
}

internal sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ConfigureEntity();
        builder.HasIndex(x => new { x.Scope, x.IdempotencyKey }).IsUnique();
        builder.HasIndex(x => x.ExpiresAtUtc);
        builder.Property(x => x.Scope).HasMaxLength(120).IsRequired();
        builder.Property(x => x.IdempotencyKey).HasMaxLength(160).IsRequired();
        builder.Property(x => x.RequestHash).HasMaxLength(128).IsRequired();
        builder.Property(x => x.ResponseBodyJson).HasColumnType("nvarchar(max)");
    }
}

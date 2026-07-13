using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

internal static class EntityConfigurationExtensions
{
    public static void ConfigureEntity<T>(this EntityTypeBuilder<T> builder)
        where T : Entity
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.Property(x => x.VersionNumber).IsConcurrencyToken().IsRequired();
    }

    public static void ConfigureAuditableEntity<T>(this EntityTypeBuilder<T> builder)
        where T : AuditableEntity
    {
        builder.ConfigureEntity();
    }

    public static void ConfigureMasterEntity<T>(this EntityTypeBuilder<T> builder)
        where T : MasterEntity
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => new { x.IsActive, x.DeletedAtUtc });
    }
}

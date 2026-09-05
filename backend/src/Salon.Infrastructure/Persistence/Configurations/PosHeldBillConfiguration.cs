using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

internal sealed class PosHeldBillConfiguration : IEntityTypeConfiguration<PosHeldBill>
{
    public void Configure(EntityTypeBuilder<PosHeldBill> builder)
    {
        builder.ConfigureAuditableEntity();

        builder.Property(item => item.Label).HasMaxLength(200).IsRequired();
        builder.Property(item => item.DraftJson).IsRequired();
        builder.Property(item => item.ContextJson);
        builder.Property(item => item.GuestNameSnapshot).HasMaxLength(200);
        builder.Property(item => item.GuestMobileSnapshot).HasMaxLength(30);
        builder.Property(item => item.Status).HasMaxLength(20).IsRequired();

        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.CreatedAtUtc })
            .HasFilter("[status] = 'ACTIVE'");
        builder.HasIndex(item => item.ConsumedInvoiceId)
            .IsUnique()
            .HasFilter("[consumed_invoice_id] IS NOT NULL");

        builder.HasOne<global::Salon.Domain.Entities.Salon>()
            .WithMany()
            .HasForeignKey(item => item.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Branch>()
            .WithMany()
            .HasForeignKey(item => item.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<SalonInvoice>()
            .WithMany()
            .HasForeignKey(item => item.ConsumedInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // The migration is committed explicitly because this model was added after the
        // numeric-ID baseline. Excluding it prevents a later broad migration from trying
        // to create the same table again before the baseline snapshot is regenerated.
        builder.ToTable("PosHeldBills", table =>
        {
            table.ExcludeFromMigrations();
            table.HasCheckConstraint(
                "ck_pos_held_bills_status",
                "[status] IN ('ACTIVE','CONSUMED','DISCARDED')");
            table.HasCheckConstraint(
                "ck_pos_held_bills_schema_version",
                "[schema_version] BETWEEN 1 AND 100");
            table.HasCheckConstraint(
                "ck_pos_held_bills_item_count",
                "[item_count] BETWEEN 1 AND 200");
        });
    }
}

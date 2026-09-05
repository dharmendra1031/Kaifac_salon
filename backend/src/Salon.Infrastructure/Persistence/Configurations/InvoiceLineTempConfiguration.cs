using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

internal sealed class InvoiceLineTempConfiguration : IEntityTypeConfiguration<InvoiceLineTemp>
{
    public void Configure(EntityTypeBuilder<InvoiceLineTemp> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.Property(item => item.LineKey).HasMaxLength(160).IsRequired();
        builder.Property(item => item.LineJson).IsRequired();
        builder.Property(item => item.DraftContextJson).IsRequired();
        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.PosNo, item.UserId, item.LineKey }).IsUnique();
        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.PosNo, item.UserId, item.DisplayOrder }).IsUnique();
        builder.HasOne<Branch>().WithMany().HasForeignKey(item => item.BranchId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(item => item.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_invoice_lines_temp_pos_no", "[pos_no] > 0");
            table.HasCheckConstraint("ck_invoice_lines_temp_display_order", "[display_order] >= 0");
        });
    }
}

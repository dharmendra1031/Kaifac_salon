using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Configurations;

internal sealed class CashRegisterSessionConfiguration : IEntityTypeConfiguration<CashRegisterSession>
{
    public void Configure(EntityTypeBuilder<CashRegisterSession> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.CashierUserId, item.Status })
            .IsUnique()
            .HasFilter("[status] = 'OPEN'");
        builder.HasIndex(item => new { item.SalonId, item.BranchId, item.OpenedAtUtc });
        builder.Property(item => item.Status).HasMaxLength(20).IsRequired();
        builder.Property(item => item.ApprovalStatus).HasMaxLength(20).IsRequired();
        builder.Property(item => item.OpeningFloatAmount).HasPrecision(19, 4);
        builder.Property(item => item.CashReceivedAmount).HasPrecision(19, 4);
        builder.Property(item => item.CashChangeAmount).HasPrecision(19, 4);
        builder.Property(item => item.CashRefundAmount).HasPrecision(19, 4);
        builder.Property(item => item.ExpectedCashAmount).HasPrecision(19, 4);
        builder.Property(item => item.DeclaredCashAmount).HasPrecision(19, 4);
        builder.Property(item => item.VarianceAmount).HasPrecision(19, 4);
        builder.Property(item => item.ApprovalReason).HasMaxLength(500);
        builder.ToTable(table =>
        {
            table.HasCheckConstraint("ck_cash_register_sessions_status", "[status] IN ('OPEN','CLOSED')");
            table.HasCheckConstraint("ck_cash_register_sessions_approval", "[approval_status] IN ('NOT_REQUIRED','PENDING','APPROVED')");
            table.HasCheckConstraint("ck_cash_register_sessions_opening_float", "[opening_float_amount] >= 0");
        });
    }
}

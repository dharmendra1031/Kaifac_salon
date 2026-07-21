using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KaifacSalon.Infrastructure.Persistence.Configurations;

// Applied after the detailed Phase 5 configurations so the approved physical table
// names remain explicit while table-specific check constraints stay co-located.
internal sealed class ZPhase5TableMappings :
    IEntityTypeConfiguration<SalonInvoice>,
    IEntityTypeConfiguration<InvoiceLine>,
    IEntityTypeConfiguration<InvoiceAdjustment>,
    IEntityTypeConfiguration<InvoiceAdjustmentAllocation>,
    IEntityTypeConfiguration<InvoiceLineEmployee>,
    IEntityTypeConfiguration<InvoiceLineTaxComponent>,
    IEntityTypeConfiguration<InvoicePayment>,
    IEntityTypeConfiguration<InvoicePaymentStatusHistory>,
    IEntityTypeConfiguration<InvoiceStatusHistory>,
    IEntityTypeConfiguration<SalesReturn>,
    IEntityTypeConfiguration<SalesReturnLine>,
    IEntityTypeConfiguration<SalesReturnStatusHistory>,
    IEntityTypeConfiguration<CustomerPackage>,
    IEntityTypeConfiguration<CustomerPackageBalance>,
    IEntityTypeConfiguration<CustomerPackageUsageTransaction>
{
    void IEntityTypeConfiguration<SalonInvoice>.Configure(EntityTypeBuilder<SalonInvoice> builder) =>
        builder.ToTable("salon_invoices");

    void IEntityTypeConfiguration<InvoiceLine>.Configure(EntityTypeBuilder<InvoiceLine> builder) =>
        builder.ToTable("invoice_lines");

    void IEntityTypeConfiguration<InvoiceAdjustment>.Configure(EntityTypeBuilder<InvoiceAdjustment> builder) =>
        builder.ToTable("invoice_adjustments");

    void IEntityTypeConfiguration<InvoiceAdjustmentAllocation>.Configure(EntityTypeBuilder<InvoiceAdjustmentAllocation> builder) =>
        builder.ToTable("invoice_adjustment_allocations");

    void IEntityTypeConfiguration<InvoiceLineEmployee>.Configure(EntityTypeBuilder<InvoiceLineEmployee> builder) =>
        builder.ToTable("invoice_line_employees");

    void IEntityTypeConfiguration<InvoiceLineTaxComponent>.Configure(EntityTypeBuilder<InvoiceLineTaxComponent> builder) =>
        builder.ToTable("invoice_line_tax_components");

    void IEntityTypeConfiguration<InvoicePayment>.Configure(EntityTypeBuilder<InvoicePayment> builder) =>
        builder.ToTable("invoice_payments");

    void IEntityTypeConfiguration<InvoicePaymentStatusHistory>.Configure(EntityTypeBuilder<InvoicePaymentStatusHistory> builder) =>
        builder.ToTable("invoice_payment_status_history");

    void IEntityTypeConfiguration<InvoiceStatusHistory>.Configure(EntityTypeBuilder<InvoiceStatusHistory> builder) =>
        builder.ToTable("invoice_status_history");

    void IEntityTypeConfiguration<SalesReturn>.Configure(EntityTypeBuilder<SalesReturn> builder) =>
        builder.ToTable("sales_returns");

    void IEntityTypeConfiguration<SalesReturnLine>.Configure(EntityTypeBuilder<SalesReturnLine> builder) =>
        builder.ToTable("sales_return_lines");

    void IEntityTypeConfiguration<SalesReturnStatusHistory>.Configure(EntityTypeBuilder<SalesReturnStatusHistory> builder) =>
        builder.ToTable("sales_return_status_history");

    void IEntityTypeConfiguration<CustomerPackage>.Configure(EntityTypeBuilder<CustomerPackage> builder) =>
        builder.ToTable("customer_packages");

    void IEntityTypeConfiguration<CustomerPackageBalance>.Configure(EntityTypeBuilder<CustomerPackageBalance> builder) =>
        builder.ToTable("customer_package_balances");

    void IEntityTypeConfiguration<CustomerPackageUsageTransaction>.Configure(EntityTypeBuilder<CustomerPackageUsageTransaction> builder) =>
        builder.ToTable("customer_package_usage_transactions");
}

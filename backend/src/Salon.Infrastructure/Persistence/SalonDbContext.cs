using System.Text;
using System.Text.RegularExpressions;
using Salon.Domain.Entities;
using SalonEntity = global::Salon.Domain.Entities.Salon;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Salon.Infrastructure.Persistence;

public sealed class SalonDbContext(DbContextOptions<SalonDbContext> options)
    : DbContext(options)
{
    private static readonly Regex BracketedSqlIdentifierRegex = new(
        @"\[([a-z_][a-z0-9_]*)\]",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public DbSet<CountryProfile> CountryProfiles => Set<CountryProfile>();
    public DbSet<Language> Languages => Set<Language>();
    public DbSet<SalonEntity> Salons => Set<SalonEntity>();
    public DbSet<SalonSettings> SalonSettings => Set<SalonSettings>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<BranchSettings> BranchSettings => Set<BranchSettings>();
    public DbSet<SalonLanguage> SalonLanguages => Set<SalonLanguage>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<SalonService> Services => Set<SalonService>();
    public DbSet<ServicePackage> ServicePackages => Set<ServicePackage>();
    public DbSet<ServicePackageItem> ServicePackageItems => Set<ServicePackageItem>();
    public DbSet<BranchServicePackage> BranchServicePackages => Set<BranchServicePackage>();
    public DbSet<BranchServicePriceOverride> BranchServicePriceOverrides => Set<BranchServicePriceOverride>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();
    public DbSet<BranchMembershipPlan> BranchMembershipPlans => Set<BranchMembershipPlan>();
    public DbSet<MembershipSubscription> MembershipSubscriptions => Set<MembershipSubscription>();
    public DbSet<LoyaltyAccount> LoyaltyAccounts => Set<LoyaltyAccount>();
    public DbSet<LoyaltyTransaction> LoyaltyTransactions => Set<LoyaltyTransaction>();
    public DbSet<EmployeeProfile> Employees => Set<EmployeeProfile>();
    public DbSet<EmployeeBranchAssignment> EmployeeBranchAssignments => Set<EmployeeBranchAssignment>();
    public DbSet<EmployeeSkill> EmployeeSkills => Set<EmployeeSkill>();
    public DbSet<EmployeeAvailabilityRule> EmployeeAvailabilityRules => Set<EmployeeAvailabilityRule>();
    public DbSet<EmployeeShift> EmployeeShifts => Set<EmployeeShift>();
    public DbSet<EmployeeTimeOff> EmployeeTimeOff => Set<EmployeeTimeOff>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<CommissionRule> CommissionRules => Set<CommissionRule>();
    public DbSet<EmployeeCommission> EmployeeCommissions => Set<EmployeeCommission>();
    public DbSet<PayrollPeriod> PayrollPeriods => Set<PayrollPeriod>();
    public DbSet<PayrollEntry> PayrollEntries => Set<PayrollEntry>();
    public DbSet<SalonAppointment> Appointments => Set<SalonAppointment>();
    public DbSet<AppointmentService> AppointmentServices => Set<AppointmentService>();
    public DbSet<AppointmentServiceEmployee> AppointmentServiceEmployees => Set<AppointmentServiceEmployee>();
    public DbSet<AppointmentStatusHistory> AppointmentStatusHistory => Set<AppointmentStatusHistory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductBarcode> ProductBarcodes => Set<ProductBarcode>();
    public DbSet<BranchProductSetting> BranchProductSettings => Set<BranchProductSetting>();
    public DbSet<BranchStockBalance> BranchStockBalances => Set<BranchStockBalance>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<PurchaseOrderStatusHistory> PurchaseOrderStatusHistory => Set<PurchaseOrderStatusHistory>();
    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptLine> GoodsReceiptLines => Set<GoodsReceiptLine>();
    public DbSet<GoodsReceiptStatusHistory> GoodsReceiptStatusHistory => Set<GoodsReceiptStatusHistory>();
    public DbSet<StockTransaction> StockTransactions => Set<StockTransaction>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<InventoryTransfer> InventoryTransfers => Set<InventoryTransfer>();
    public DbSet<InventoryTransferLine> InventoryTransferLines => Set<InventoryTransferLine>();
    public DbSet<InventoryTransferStatusHistory> InventoryTransferStatusHistory => Set<InventoryTransferStatusHistory>();
    public DbSet<SalonInvoice> SalonInvoices => Set<SalonInvoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<InvoiceLineTemp> InvoiceLinesTemp => Set<InvoiceLineTemp>();
    public DbSet<InvoiceAdjustment> InvoiceAdjustments => Set<InvoiceAdjustment>();
    public DbSet<InvoiceAdjustmentAllocation> InvoiceAdjustmentAllocations => Set<InvoiceAdjustmentAllocation>();
    public DbSet<InvoiceLineEmployee> InvoiceLineEmployees => Set<InvoiceLineEmployee>();
    public DbSet<InvoiceLineTaxComponent> InvoiceLineTaxComponents => Set<InvoiceLineTaxComponent>();
    public DbSet<InvoicePayment> InvoicePayments => Set<InvoicePayment>();
    public DbSet<CashRegisterSession> CashRegisterSessions => Set<CashRegisterSession>();
    public DbSet<InvoicePaymentStatusHistory> InvoicePaymentStatusHistory => Set<InvoicePaymentStatusHistory>();
    public DbSet<InvoiceStatusHistory> InvoiceStatusHistory => Set<InvoiceStatusHistory>();
    public DbSet<SalesReturn> SalesReturns => Set<SalesReturn>();
    public DbSet<SalesReturnLine> SalesReturnLines => Set<SalesReturnLine>();
    public DbSet<SalesReturnStatusHistory> SalesReturnStatusHistory => Set<SalesReturnStatusHistory>();
    public DbSet<CustomerPackage> CustomerPackages => Set<CustomerPackage>();
    public DbSet<CustomerPackageBalance> CustomerPackageBalances => Set<CustomerPackageBalance>();
    public DbSet<CustomerPackageUsageTransaction> CustomerPackageUsageTransactions => Set<CustomerPackageUsageTransaction>();
    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<CustomerActivation> CustomerActivations => Set<CustomerActivation>();
    public DbSet<CustomerNotification> CustomerNotifications => Set<CustomerNotification>();
    public DbSet<CustomerDeviceRegistration> CustomerDeviceRegistrations => Set<CustomerDeviceRegistration>();
    public DbSet<CustomerPasswordResetChallenge> CustomerPasswordResetChallenges => Set<CustomerPasswordResetChallenge>();
    public DbSet<CustomerSignupChallenge> CustomerSignupChallenges => Set<CustomerSignupChallenge>();
    public DbSet<CustomerAppointmentReview> CustomerAppointmentReviews => Set<CustomerAppointmentReview>();
    public DbSet<CustomerFavourite> CustomerFavourites => Set<CustomerFavourite>();
    public DbSet<CustomerOffer> CustomerOffers => Set<CustomerOffer>();
    public DbSet<CustomerOfferBranch> CustomerOfferBranches => Set<CustomerOfferBranch>();
    public DbSet<CustomerOfferService> CustomerOfferServices => Set<CustomerOfferService>();
    public DbSet<CustomerOfferRedemption> CustomerOfferRedemptions => Set<CustomerOfferRedemption>();
    public DbSet<UserBranchAccess> UserBranchAccess => Set<UserBranchAccess>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<UserRoleAssignment> UserRoleAssignments => Set<UserRoleAssignment>();
    public DbSet<SettingDefinition> SettingDefinitions => Set<SettingDefinition>();
    public DbSet<SalonSettingValue> SalonSettingValues => Set<SalonSettingValue>();
    public DbSet<BranchSettingValue> BranchSettingValues => Set<BranchSettingValue>();
    public DbSet<ModuleCatalog> ModuleCatalog => Set<ModuleCatalog>();
    public DbSet<ModuleDependency> ModuleDependencies => Set<ModuleDependency>();
    public DbSet<SalonModuleEntitlement> SalonModuleEntitlements => Set<SalonModuleEntitlement>();
    public DbSet<SalonModuleSetting> SalonModuleSettings => Set<SalonModuleSetting>();
    public DbSet<BranchModuleOverride> BranchModuleOverrides => Set<BranchModuleOverride>();
    public DbSet<PaymentMethodCatalog> PaymentMethodCatalog => Set<PaymentMethodCatalog>();
    public DbSet<SalonPaymentMethod> SalonPaymentMethods => Set<SalonPaymentMethod>();
    public DbSet<BranchPaymentMethodOverride> BranchPaymentMethodOverrides => Set<BranchPaymentMethodOverride>();
    public DbSet<TaxScheme> TaxSchemes => Set<TaxScheme>();
    public DbSet<TaxComponent> TaxComponents => Set<TaxComponent>();
    public DbSet<TaxRate> TaxRates => Set<TaxRate>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<DocumentSequence> DocumentSequences => Set<DocumentSequence>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SettingChangeHistory> SettingChangeHistory => Set<SettingChangeHistory>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SalonDbContext).Assembly);
        ApplySqlServerConventions(modelBuilder);
        ValidateRelationalCheckConstraints(modelBuilder);
    }

    public override int SaveChanges()
    {
        EnforceImmutableLoyaltyTransactions();
        EnforceImmutableAppointmentStatusHistory();
        EnforceImmutableInventoryLedgers();
        EnforceImmutableInventoryStatusHistory();
        EnforceProtectedInventoryDocuments();
        EnforceImmutablePosHistory();
        EnforceProtectedPosDocuments();
        EnforceImmutableEmployeeCommissions();
        EnforceProtectedPayroll();
        TouchAffectedServiceCategories();
        ApplyAuditAndConcurrencyValues();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        EnforceImmutableLoyaltyTransactions();
        EnforceImmutableAppointmentStatusHistory();
        EnforceImmutableInventoryLedgers();
        EnforceImmutableInventoryStatusHistory();
        EnforceProtectedInventoryDocuments();
        EnforceImmutablePosHistory();
        EnforceProtectedPosDocuments();
        EnforceImmutableEmployeeCommissions();
        EnforceProtectedPayroll();
        TouchAffectedServiceCategories();
        ApplyAuditAndConcurrencyValues();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void EnforceImmutableLoyaltyTransactions()
    {
        if (ChangeTracker.Entries<LoyaltyTransaction>().Any(entry => entry.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Loyalty transactions are immutable. Create a reversal transaction instead of modifying or deleting a ledger entry.");
    }

    private void EnforceImmutableEmployeeCommissions()
    {
        if (ChangeTracker.Entries<EmployeeCommission>().Any(entry => entry.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Employee commission earnings are immutable. Create a linked reversal instead.");
    }

    private void EnforceProtectedPayroll()
    {
        if (ChangeTracker.Entries<PayrollPeriod>().Any(entry => entry.State == EntityState.Deleted))
            throw new InvalidOperationException("Payroll periods cannot be deleted.");
        if (ChangeTracker.Entries<PayrollEntry>().Any(entry => entry.State == EntityState.Deleted && entry.OriginalValues.GetValue<string>(nameof(PayrollEntry.Status)) != PayrollStatuses.Draft))
            throw new InvalidOperationException("Only draft payroll entries may be recalculated.");
        if (ChangeTracker.Entries<PayrollEntry>().Any(entry => entry.State == EntityState.Modified &&
            entry.OriginalValues.GetValue<string>(nameof(PayrollEntry.Status)) is PayrollStatuses.Approved or PayrollStatuses.Paid or PayrollStatuses.Cancelled &&
            !(entry.OriginalValues.GetValue<string>(nameof(PayrollEntry.Status)) == PayrollStatuses.Approved && entry.Entity.Status == PayrollStatuses.Paid)))
            throw new InvalidOperationException("Approved, paid, or cancelled payroll entries are immutable.");
        if (ChangeTracker.Entries<PayrollPeriod>().Any(entry => entry.State == EntityState.Modified && entry.OriginalValues.GetValue<string>(nameof(PayrollPeriod.Status)) is PayrollStatuses.Paid or PayrollStatuses.Cancelled))
            throw new InvalidOperationException("Paid or cancelled payroll periods are immutable.");
    }

    private void EnforceImmutableAppointmentStatusHistory()
    {
        if (ChangeTracker.Entries<AppointmentStatusHistory>().Any(entry => entry.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Appointment status history is immutable. Append a new lifecycle event instead of modifying or deleting history.");
    }

    private void EnforceImmutableInventoryLedgers()
    {
        if (ChangeTracker.Entries<StockTransaction>().Any(entry => entry.State is EntityState.Modified or EntityState.Deleted) ||
            ChangeTracker.Entries<StockMovement>().Any(entry => entry.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Posted stock transactions and movements are immutable. Create a linked reversal transaction instead of modifying or deleting inventory history.");
    }

    private void EnforceImmutableInventoryStatusHistory()
    {
        if (ChangeTracker.Entries<PurchaseOrderStatusHistory>().Any(entry => entry.State is EntityState.Modified or EntityState.Deleted) ||
            ChangeTracker.Entries<GoodsReceiptStatusHistory>().Any(entry => entry.State is EntityState.Modified or EntityState.Deleted) ||
            ChangeTracker.Entries<InventoryTransferStatusHistory>().Any(entry => entry.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("Inventory and purchase status history is immutable. Append a new lifecycle event instead of modifying or deleting history.");
    }

    private void EnforceProtectedInventoryDocuments()
    {
        if (ChangeTracker.Entries<PurchaseOrder>().Any(entry => entry.State == EntityState.Deleted) ||
            ChangeTracker.Entries<GoodsReceipt>().Any(entry => entry.State == EntityState.Deleted) ||
            ChangeTracker.Entries<InventoryTransfer>().Any(entry => entry.State == EntityState.Deleted))
            throw new InvalidOperationException("Purchase, receipt and transfer documents cannot be deleted. Use their audited cancel, reject, close or void lifecycle action.");

        foreach (var entry in ChangeTracker.Entries<PurchaseOrderLine>()
                     .Where(entry => entry.State is EntityState.Modified or EntityState.Deleted))
        {
            var parent = ChangeTracker.Entries<PurchaseOrder>()
                .FirstOrDefault(item => item.Entity.Id == entry.Entity.PurchaseOrderId)?.Entity;
            if (parent is null)
                throw new InvalidOperationException("Tracked purchase-order parent is required for line changes.");
            if (parent.Status == PurchaseOrderStatuses.Draft) continue;
            if (entry.State == EntityState.Deleted || HasDisallowedChanges(entry, PurchaseOrderOperationalFields))
                throw new InvalidOperationException("Posted purchase-order lines are immutable except for controlled received-quantity updates.");
        }

        foreach (var entry in ChangeTracker.Entries<GoodsReceiptLine>()
                     .Where(entry => entry.State is EntityState.Modified or EntityState.Deleted))
        {
            var parent = ChangeTracker.Entries<GoodsReceipt>()
                .FirstOrDefault(item => item.Entity.Id == entry.Entity.GoodsReceiptId)?.Entity;
            if (parent is null || parent.Status != GoodsReceiptStatuses.Draft)
                throw new InvalidOperationException("Goods-receipt lines can be changed only while the tracked receipt is in DRAFT status.");
        }

        foreach (var entry in ChangeTracker.Entries<InventoryTransferLine>()
                     .Where(entry => entry.State is EntityState.Modified or EntityState.Deleted))
        {
            var parent = ChangeTracker.Entries<InventoryTransfer>()
                .FirstOrDefault(item => item.Entity.Id == entry.Entity.InventoryTransferId)?.Entity;
            if (parent is null)
                throw new InvalidOperationException("Tracked inventory-transfer parent is required for line changes.");
            if (parent.Status == InventoryTransferStatuses.Draft) continue;
            if (entry.State == EntityState.Deleted || HasDisallowedChanges(entry, TransferOperationalFields))
                throw new InvalidOperationException("Posted transfer lines are immutable except for controlled shipment and receipt quantities.");
        }
    }

    private void EnforceImmutablePosHistory()
    {
        var changedTypes = ChangeTracker.Entries()
            .Where(entry => (entry.State == EntityState.Modified || entry.State == EntityState.Deleted) &&
                            (entry.Entity is InvoicePaymentStatusHistory ||
                             entry.Entity is InvoiceStatusHistory ||
                             entry.Entity is SalesReturnStatusHistory ||
                             entry.Entity is CustomerPackageUsageTransaction))
            .Select(entry => entry.Metadata.ClrType.Name)
            .Distinct()
            .OrderBy(name => name)
            .ToArray();

        if (changedTypes.Length > 0)
            throw new InvalidOperationException(
                $"POS status and package-usage history is immutable ({string.Join(", ", changedTypes)}). " +
                "Append a compensating event instead.");
    }

    private void EnforceProtectedPosDocuments()
    {
        if (ChangeTracker.Entries<SalonInvoice>().Any(entry => entry.State == EntityState.Deleted) ||
            ChangeTracker.Entries<InvoicePayment>().Any(entry => entry.State == EntityState.Deleted) ||
            ChangeTracker.Entries<SalesReturn>().Any(entry => entry.State == EntityState.Deleted) ||
            ChangeTracker.Entries<CustomerPackage>().Any(entry => entry.State == EntityState.Deleted) ||
            ChangeTracker.Entries<CustomerPackageBalance>().Any(entry => entry.State == EntityState.Deleted))
            throw new InvalidOperationException("Invoices, payments, returns and purchased-package records cannot be deleted. Use their audited lifecycle operations.");

        foreach (var entry in ChangeTracker.Entries<InvoiceLine>().Where(IsMutating))
        {
            if (!IsTrackedDraftInvoice(entry.Entity.InvoiceId))
                throw new InvalidOperationException("Invoice lines can be changed only while the tracked invoice is in DRAFT status.");
        }

        foreach (var invoiceId in ChangeTracker.Entries<InvoiceAdjustment>().Where(IsMutating).Select(x => x.Entity.InvoiceId)
                     .Concat(ChangeTracker.Entries<InvoiceAdjustmentAllocation>().Where(IsMutating).Select(x => x.Entity.InvoiceId))
                     .Concat(ChangeTracker.Entries<InvoiceLineEmployee>().Where(IsMutating).Select(x => x.Entity.InvoiceId))
                     .Concat(ChangeTracker.Entries<InvoiceLineTaxComponent>().Where(IsMutating).Select(x => x.Entity.InvoiceId))
                     .Distinct())
        {
            if (!IsTrackedDraftInvoice(invoiceId))
                throw new InvalidOperationException("Invoice adjustments, allocations, employee attribution and tax snapshots can change only while the tracked invoice is in DRAFT status.");
        }

        foreach (var entry in ChangeTracker.Entries<SalesReturnLine>().Where(IsMutating))
        {
            if (!IsTrackedDraftReturn(entry.Entity.SalesReturnId))
                throw new InvalidOperationException("Return lines can be changed only while the tracked return is in DRAFT status.");
        }

        foreach (var entry in ChangeTracker.Entries<SalonInvoice>().Where(x => x.State == EntityState.Modified))
        {
            if (entry.Property(x => x.Status).OriginalValue == InvoiceStatuses.Draft) continue;
            if (HasDisallowedChanges(entry, PostedInvoiceOperationalFields))
                throw new InvalidOperationException("Posted invoice commercial and snapshot fields are immutable.");
        }

        foreach (var entry in ChangeTracker.Entries<SalesReturn>().Where(x => x.State == EntityState.Modified))
        {
            if (entry.Property(x => x.Status).OriginalValue != SalesReturnStatuses.Draft)
                throw new InvalidOperationException("A posted or voided sales return is immutable.");
        }

        foreach (var entry in ChangeTracker.Entries<InvoicePayment>().Where(entry => entry.State == EntityState.Modified))
        {
            var allowedFields = entry.Property(item => item.Status).OriginalValue == InvoicePaymentStatuses.Pending
                ? PendingPaymentOperationalFields
                : NoOperationalFields;
            if (HasDisallowedChanges(entry, allowedFields))
                throw new InvalidOperationException("Payment ownership, method, amount, cash, idempotency and terminal snapshots are immutable.");
        }

        foreach (var entry in ChangeTracker.Entries<CustomerPackage>().Where(entry => entry.State == EntityState.Modified))
        {
            if (HasDisallowedChanges(entry, CustomerPackageOperationalFields))
                throw new InvalidOperationException("Purchased-package ownership, invoice links, dates and commercial snapshots are immutable.");
        }

        foreach (var entry in ChangeTracker.Entries<CustomerPackageBalance>().Where(entry => entry.State == EntityState.Modified))
        {
            if (HasDisallowedChanges(entry, CustomerPackageBalanceOperationalFields))
                throw new InvalidOperationException("Purchased-package balance identity and opening quantity are immutable.");

            var hasLedgerEntry = ChangeTracker.Entries<CustomerPackageUsageTransaction>().Any(item =>
                item.State == EntityState.Added &&
                item.Entity.CustomerPackageBalanceId == entry.Entity.Id &&
                item.Entity.CustomerPackageId == entry.Entity.CustomerPackageId &&
                item.Entity.SalonId == entry.Entity.SalonId);
            if (!hasLedgerEntry)
                throw new InvalidOperationException("A purchased-package balance can change only with an appended package-usage transaction.");
        }
    }

    private static bool IsChangedOrDeleted<TEntity>(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<TEntity> entry)
        where TEntity : class => entry.State is EntityState.Modified or EntityState.Deleted;

    private static bool IsMutating<TEntity>(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<TEntity> entry)
        where TEntity : class => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted;

    private bool IsTrackedDraftInvoice(long invoiceId)
    {
        var entry = ChangeTracker.Entries<SalonInvoice>().FirstOrDefault(x => x.Entity.Id == invoiceId);
        return entry is not null && (entry.State == EntityState.Added ||
            (entry.State == EntityState.Modified
                ? entry.Property(x => x.Status).OriginalValue
                : entry.Entity.Status) == InvoiceStatuses.Draft);
    }

    private bool IsTrackedDraftReturn(long salesReturnId)
    {
        var entry = ChangeTracker.Entries<SalesReturn>().FirstOrDefault(x => x.Entity.Id == salesReturnId);
        return entry is not null && (entry.State == EntityState.Added ||
            (entry.State == EntityState.Modified
                ? entry.Property(x => x.Status).OriginalValue
                : entry.Entity.Status) == SalesReturnStatuses.Draft);
    }

    private static readonly IReadOnlySet<string> PostedInvoiceOperationalFields =
        new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(SalonInvoice.Status),
            nameof(SalonInvoice.SettlementStatus),
            nameof(SalonInvoice.RefundedAmount),
            nameof(SalonInvoice.VoidedAtUtc),
            nameof(SalonInvoice.VoidReason),
            nameof(SalonInvoice.UpdatedByUserId)
        };

    private static readonly IReadOnlySet<string> NoOperationalFields =
        new HashSet<string>(StringComparer.Ordinal);

    private static readonly IReadOnlySet<string> PendingPaymentOperationalFields =
        new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(InvoicePayment.PaymentNumber),
            nameof(InvoicePayment.Status),
            nameof(InvoicePayment.ExternalReference),
            nameof(InvoicePayment.ProviderReference),
            nameof(InvoicePayment.MaskedDisplayData),
            nameof(InvoicePayment.SucceededAtUtc),
            nameof(InvoicePayment.FailedAtUtc),
            nameof(InvoicePayment.CancelledAtUtc),
            nameof(InvoicePayment.FailureReason),
            nameof(InvoicePayment.MetadataJson),
            nameof(InvoicePayment.UpdatedByUserId)
        };

    private static readonly IReadOnlySet<string> CustomerPackageOperationalFields =
        new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(CustomerPackage.Status),
            nameof(CustomerPackage.CancelledAtUtc),
            nameof(CustomerPackage.CancellationReason),
            nameof(CustomerPackage.UpdatedByUserId)
        };

    private static readonly IReadOnlySet<string> CustomerPackageBalanceOperationalFields =
        new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(CustomerPackageBalance.ConsumedQuantity),
            nameof(CustomerPackageBalance.ExpiredQuantity),
            nameof(CustomerPackageBalance.CancelledQuantity),
            nameof(CustomerPackageBalance.RemainingQuantity),
            nameof(CustomerPackageBalance.LastTransactionAtUtc),
            nameof(CustomerPackageBalance.UpdatedByUserId)
        };

    private static readonly IReadOnlySet<string> PurchaseOrderOperationalFields =
        new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(PurchaseOrderLine.ReceivedQuantity),
            nameof(PurchaseOrderLine.UpdatedByUserId)
        };

    private static readonly IReadOnlySet<string> TransferOperationalFields =
        new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(InventoryTransferLine.ShippedQuantity),
            nameof(InventoryTransferLine.ReceivedQuantity),
            nameof(InventoryTransferLine.UnitCostSnapshot),
            nameof(InventoryTransferLine.UpdatedByUserId)
        };

    private static bool HasDisallowedChanges<TEntity>(
        Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<TEntity> entry,
        IReadOnlySet<string> allowedFields)
        where TEntity : class =>
        entry.Properties.Any(property => property.IsModified && !allowedFields.Contains(property.Metadata.Name));

    private void TouchAffectedServiceCategories()
    {
        var affectedCategoryIds = new HashSet<long>();
        foreach (var serviceEntry in ChangeTracker.Entries<SalonService>())
        {
            if (serviceEntry.State is not (EntityState.Added or EntityState.Modified)) continue;
            affectedCategoryIds.Add(serviceEntry.Entity.ServiceCategoryId);
            if (serviceEntry.State == EntityState.Modified)
                affectedCategoryIds.Add(serviceEntry.Property(item => item.ServiceCategoryId).OriginalValue);
        }
        if (affectedCategoryIds.Count == 0) return;
        foreach (var categoryEntry in ChangeTracker.Entries<ServiceCategory>())
        {
            if (!affectedCategoryIds.Contains(categoryEntry.Entity.Id) || categoryEntry.State != EntityState.Unchanged) continue;
            categoryEntry.Property(item => item.UpdatedAtUtc).IsModified = true;
        }
    }

    private void ApplyAuditAndConcurrencyValues()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAtUtc = now;
                entry.Entity.VersionNumber = 1;
            }
            //else if (entry.State == EntityState.Modified)
            //{
            //    entry.Entity.UpdatedAtUtc = now;
            //    entry.Entity.VersionNumber += 1;
            //}
            if (entry.State != EntityState.Modified)
                continue;

            // Customer create hone ke baad sirf temporary customer code ko
            // final CUS-XXXXXXXX code me convert kiya jata hai.
            // Is internal change ko actual user update nahi maana jayega.
            if (IsCustomerCodeFinalization(entry))
                continue;

            entry.Entity.UpdatedAtUtc = now;
            entry.Entity.VersionNumber += 1;

        }
    }

    private static bool IsCustomerCodeFinalization(
    Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<Entity> entry)
    {
        if (entry.Entity is not Customer)
            return false;

        var modifiedProperties = entry.Properties
            .Where(property => property.IsModified)
            .ToArray();

        if (modifiedProperties.Length != 1)
            return false;

        var codeProperty = modifiedProperties[0];

        if (codeProperty.Metadata.Name != nameof(Customer.Code))
            return false;

        var originalCode = codeProperty.OriginalValue as string;
        var currentCode = codeProperty.CurrentValue as string;

        return originalCode?.StartsWith(
                   "CUS-PENDING-",
                   StringComparison.Ordinal) == true
               &&
               currentCode?.StartsWith(
                   "CUS-",
                   StringComparison.Ordinal) == true;
    }

    private static void ApplySqlServerConventions(ModelBuilder modelBuilder)
    {
        modelBuilder.Model.SetMaxIdentifierLength(128);
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName();
            if (!string.IsNullOrWhiteSpace(tableName)) entityType.SetTableName(ToSnakeCase(tableName));
            foreach (var property in entityType.GetProperties())
            {
                if (property.FindAnnotation(RelationalAnnotationNames.ColumnName) is null)
                    property.SetColumnName(ToSnakeCase(property.Name));

                var clrType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if ((clrType == typeof(DateTime) || clrType == typeof(DateTimeOffset)) &&
                    property.GetPrecision() is null)
                {
                    property.SetPrecision(6);
                }
                else if (clrType == typeof(decimal) && property.GetPrecision() is null)
                {
                    property.SetPrecision(19);
                    property.SetScale(4);
                }
            }
        }
    }

    private static void ValidateRelationalCheckConstraints(ModelBuilder modelBuilder)
    {
        var tableMappings = modelBuilder.Model.GetEntityTypes()
            .Select(entityType => new
            {
                EntityType = entityType,
                TableName = entityType.GetTableName(),
                Schema = entityType.GetSchema()
            })
            .Where(item => !string.IsNullOrWhiteSpace(item.TableName))
            .GroupBy(item => new { item.TableName, item.Schema });

        foreach (var tableMapping in tableMappings)
        {
            var tableName = tableMapping.Key.TableName!;
            var storeObject = StoreObjectIdentifier.Table(tableName, tableMapping.Key.Schema);
            var columnNames = tableMapping
                .SelectMany(item => item.EntityType.GetProperties())
                .Select(property => property.GetColumnName(storeObject))
                .Where(columnName => !string.IsNullOrWhiteSpace(columnName))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var checkConstraint in tableMapping
                         .SelectMany(item => item.EntityType.GetCheckConstraints())
                         .DistinctBy(item => item.Name))
            {
                var missingColumns = BracketedSqlIdentifierRegex
                    .Matches(checkConstraint.Sql)
                    .Select(match => match.Groups[1].Value)
                    .Where(identifier => !columnNames.Contains(identifier))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                if (missingColumns.Length == 0) continue;

                throw new InvalidOperationException(
                    $"Check constraint '{checkConstraint.Name}' on table '{tableName}' references unmapped column(s): {string.Join(", ", missingColumns)}.");
            }
        }
    }

    private static string ToSnakeCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        var builder = new StringBuilder(value.Length + 10);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (char.IsUpper(character))
            {
                if (index > 0 && value[index - 1] != '_') builder.Append('_');
                builder.Append(char.ToLowerInvariant(character));
            }
            else builder.Append(character);
        }
        return builder.ToString();
    }
}

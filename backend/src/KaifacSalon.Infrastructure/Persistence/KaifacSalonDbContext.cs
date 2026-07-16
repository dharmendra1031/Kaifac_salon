using System.Text;
using KaifacSalon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KaifacSalon.Infrastructure.Persistence;

public sealed class KaifacSalonDbContext(DbContextOptions<KaifacSalonDbContext> options)
    : DbContext(options)
{
    public DbSet<CountryProfile> CountryProfiles => Set<CountryProfile>();
    public DbSet<Language> Languages => Set<Language>();
    public DbSet<Salon> Salons => Set<Salon>();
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

    public DbSet<SalonAppointment> Appointments => Set<SalonAppointment>();
    public DbSet<AppointmentService> AppointmentServices => Set<AppointmentService>();
    public DbSet<AppointmentServiceEmployee> AppointmentServiceEmployees => Set<AppointmentServiceEmployee>();
    public DbSet<AppointmentStatusHistory> AppointmentStatusHistory => Set<AppointmentStatusHistory>();

    public DbSet<SalonInvoice> Invoices => Set<SalonInvoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<InvoiceLineEmployee> InvoiceLineEmployees => Set<InvoiceLineEmployee>();
    public DbSet<InvoiceLineTaxComponent> InvoiceLineTaxComponents => Set<InvoiceLineTaxComponent>();
    public DbSet<InvoicePayment> InvoicePayments => Set<InvoicePayment>();
    public DbSet<InvoiceStatusHistory> InvoiceStatusHistory => Set<InvoiceStatusHistory>();

    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductBarcode> ProductBarcodes => Set<ProductBarcode>();
    public DbSet<BranchProductSetting> BranchProductSettings => Set<BranchProductSetting>();
    public DbSet<BranchStockBalance> BranchStockBalances => Set<BranchStockBalance>();

    public DbSet<AppUser> AppUsers => Set<AppUser>();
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

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KaifacSalonDbContext).Assembly);
        ApplySqlServerConventions(modelBuilder);
    }

    public override int SaveChanges()
    {
        EnforceImmutableLoyaltyTransactions();
        EnforceImmutableAppointmentStatusHistory();
        EnforceInvoiceFinancialHistory();
        TouchAffectedServiceCategories();
        ApplyAuditAndConcurrencyValues();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        EnforceImmutableLoyaltyTransactions();
        EnforceImmutableAppointmentStatusHistory();
        EnforceInvoiceFinancialHistory();
        TouchAffectedServiceCategories();
        ApplyAuditAndConcurrencyValues();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void EnforceImmutableLoyaltyTransactions()
    {
        if (ChangeTracker.Entries<LoyaltyTransaction>().Any(entry =>
                entry.State is EntityState.Modified or EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Loyalty transactions are immutable. Create a reversal transaction instead of modifying or deleting a ledger entry.");
        }
    }

    private void EnforceImmutableAppointmentStatusHistory()
    {
        if (ChangeTracker.Entries<AppointmentStatusHistory>().Any(entry =>
                entry.State is EntityState.Modified or EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Appointment status history is immutable. Append a new lifecycle event instead of modifying or deleting history.");
        }
    }

    private void EnforceInvoiceFinancialHistory()
    {
        if (ChangeTracker.Entries<SalonInvoice>().Any(entry => entry.State == EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Invoices cannot be deleted. Void an eligible invoice so the commercial audit trail remains intact.");
        }

        if (ChangeTracker.Entries<InvoiceStatusHistory>().Any(entry =>
                entry.State is EntityState.Modified or EntityState.Deleted))
        {
            throw new InvalidOperationException(
                "Invoice status history is immutable. Append a new lifecycle event instead of modifying or deleting history.");
        }

        foreach (var entry in ChangeTracker.Entries<InvoicePayment>())
        {
            if (entry.State == EntityState.Deleted)
            {
                throw new InvalidOperationException(
                    "Invoice payments cannot be deleted. Create a linked refund entry instead.");
            }

            if (entry.State != EntityState.Modified)
            {
                continue;
            }

            var originalStatus = entry.Property(item => item.Status).OriginalValue;
            if (!string.Equals(
                    originalStatus,
                    InvoicePaymentStatuses.Pending,
                    StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "A settled, failed or cancelled payment is immutable. Append a linked refund or a new payment attempt instead.");
            }

            string[] immutableProperties =
            [
                nameof(InvoicePayment.SalonId),
                nameof(InvoicePayment.BranchId),
                nameof(InvoicePayment.InvoiceId),
                nameof(InvoicePayment.ParentPaymentId),
                nameof(InvoicePayment.PaymentNumber),
                nameof(InvoicePayment.PaymentMethodId),
                nameof(InvoicePayment.PaymentMethodCodeSnapshot),
                nameof(InvoicePayment.PaymentMethodNameSnapshot),
                nameof(InvoicePayment.Direction),
                nameof(InvoicePayment.Amount),
                nameof(InvoicePayment.TipAmount),
                nameof(InvoicePayment.CurrencyCodeSnapshot),
                nameof(InvoicePayment.IdempotencyKey),
                nameof(InvoicePayment.ReceivedAtUtc),
                nameof(InvoicePayment.CreatedAtUtc),
                nameof(InvoicePayment.CreatedByUserId)
            ];

            if (immutableProperties.Any(propertyName => entry.Property(propertyName).IsModified))
            {
                throw new InvalidOperationException(
                    "Payment identity, ownership and financial amount fields cannot be changed after creation.");
            }
        }
    }

    private void TouchAffectedServiceCategories()
    {
        var affectedCategoryIds = new HashSet<Guid>();

        foreach (var serviceEntry in ChangeTracker.Entries<SalonService>())
        {
            if (serviceEntry.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            affectedCategoryIds.Add(serviceEntry.Entity.ServiceCategoryId);
            if (serviceEntry.State == EntityState.Modified)
            {
                affectedCategoryIds.Add(
                    serviceEntry.Property(item => item.ServiceCategoryId).OriginalValue);
            }
        }

        if (affectedCategoryIds.Count == 0)
        {
            return;
        }

        foreach (var categoryEntry in ChangeTracker.Entries<ServiceCategory>())
        {
            if (!affectedCategoryIds.Contains(categoryEntry.Entity.Id) ||
                categoryEntry.State != EntityState.Unchanged)
            {
                continue;
            }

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
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAtUtc = now;
                entry.Entity.VersionNumber += 1;
            }
        }
    }

    private static void ApplySqlServerConventions(ModelBuilder modelBuilder)
    {
        modelBuilder.Model.SetMaxIdentifierLength(128);

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            var tableName = entityType.GetTableName();
            if (!string.IsNullOrWhiteSpace(tableName))
            {
                entityType.SetTableName(ToSnakeCase(tableName));
            }

            foreach (var property in entityType.GetProperties())
            {
                property.SetColumnName(ToSnakeCase(property.Name));

                var clrType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
                if (clrType == typeof(DateTime) || clrType == typeof(DateTimeOffset))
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

    private static string ToSnakeCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        var builder = new StringBuilder(value.Length + 10);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (char.IsUpper(character))
            {
                if (index > 0 && value[index - 1] != '_')
                {
                    builder.Append('_');
                }

                builder.Append(char.ToLowerInvariant(character));
            }
            else
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }
}

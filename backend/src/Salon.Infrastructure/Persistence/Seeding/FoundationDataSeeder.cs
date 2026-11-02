using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Persistence.Seeding;

public sealed class FoundationDataSeeder(SalonDbContext dbContext)
{
    private readonly SalonDbContext _dbContext = dbContext;

    public async Task<FoundationSeedResult> SeedAsync(CancellationToken cancellationToken = default)
    {
        var countries = BuildCountries();
        var languages = BuildLanguages();
        var modules = BuildModules();
        var paymentMethods = BuildPaymentMethods();
        var permissions = BuildPermissions();
        var settingDefinitions = BuildSettingDefinitions();

        var added = 0;
        var updated = 0;

        var result = await UpsertAsync(
            _dbContext.CountryProfiles,
            countries,
            item => item.CountryCode,
            cancellationToken);
        added += result.Added;
        updated += result.Updated;

        result = await UpsertAsync(
            _dbContext.Languages,
            languages,
            item => item.Code,
            cancellationToken);
        added += result.Added;
        updated += result.Updated;

        result = await UpsertAsync(
            _dbContext.ModuleCatalog,
            modules,
            item => item.Code,
            cancellationToken);
        added += result.Added;
        updated += result.Updated;

        result = await UpsertAsync(
            _dbContext.PaymentMethodCatalog,
            paymentMethods,
            item => item.Code,
            cancellationToken);
        added += result.Added;
        updated += result.Updated;

        result = await UpsertAsync(
            _dbContext.Permissions,
            permissions,
            item => item.Code,
            cancellationToken);
        added += result.Added;
        updated += result.Updated;

        result = await UpsertAsync(
            _dbContext.SettingDefinitions,
            settingDefinitions,
            item => item.Key,
            cancellationToken);
        added += result.Added;
        updated += result.Updated;

        await _dbContext.SaveChangesAsync(cancellationToken);

        var dependencyDefinitions = BuildModuleDependencies();
        var dependencyAdded = await SeedModuleDependenciesAsync(
            dependencyDefinitions,
            cancellationToken);
        added += dependencyAdded;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new FoundationSeedResult(
            Added: added,
            Updated: updated,
            Countries: countries.Length,
            Languages: languages.Length,
            Modules: modules.Length,
            ModuleDependencies: dependencyDefinitions.Length,
            PaymentMethods: paymentMethods.Length,
            Permissions: permissions.Length,
            SettingDefinitions: settingDefinitions.Length);
    }

    private async Task<SeedOperationResult> UpsertAsync<TEntity>(
        DbSet<TEntity> set,
        IReadOnlyCollection<TEntity> seedItems,
        Func<TEntity, string> keySelector,
        CancellationToken cancellationToken)
        where TEntity : Entity
    {
        var existingItems = await set.ToListAsync(cancellationToken);
        var existingByKey = existingItems.ToDictionary(
            keySelector,
            StringComparer.OrdinalIgnoreCase);

        var added = 0;
        var updated = 0;

        foreach (var seedItem in seedItems)
        {
            var key = keySelector(seedItem);
            if (!existingByKey.TryGetValue(key, out var existingItem))
            {
                set.Add(seedItem);
                existingByKey[key] = seedItem;
                added++;
                continue;
            }

            PreserveSystemValues(existingItem, seedItem);
            var entry = _dbContext.Entry(existingItem);
            entry.CurrentValues.SetValues(seedItem);

            if (entry.Properties.Any(property => property.IsModified))
            {
                updated++;
            }
        }

        return new SeedOperationResult(added, updated);
    }

    private async Task<int> SeedModuleDependenciesAsync(
        IReadOnlyCollection<ModuleDependencyDefinition> definitions,
        CancellationToken cancellationToken)
    {
        var modulesByCode = await _dbContext.ModuleCatalog
            .ToDictionaryAsync(item => item.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var existingDependencies = await _dbContext.ModuleDependencies
            .AsNoTracking()
            .Select(item => new { item.ModuleId, item.DependsOnModuleId })
            .ToListAsync(cancellationToken);

        var existingKeys = existingDependencies
            .Select(item => (item.ModuleId, item.DependsOnModuleId))
            .ToHashSet();

        var added = 0;
        foreach (var definition in definitions)
        {
            if (!modulesByCode.TryGetValue(definition.ModuleCode, out var module))
            {
                throw new InvalidOperationException(
                    $"Cannot seed dependency because module '{definition.ModuleCode}' does not exist.");
            }

            if (!modulesByCode.TryGetValue(definition.DependsOnModuleCode, out var dependency))
            {
                throw new InvalidOperationException(
                    $"Cannot seed dependency because module '{definition.DependsOnModuleCode}' does not exist.");
            }

            var key = (module.Id, dependency.Id);
            if (!existingKeys.Add(key))
            {
                continue;
            }

            _dbContext.ModuleDependencies.Add(new ModuleDependency
            {
                ModuleId = module.Id,
                DependsOnModuleId = dependency.Id
            });
            added++;
        }

        return added;
    }

    private static void PreserveSystemValues<TEntity>(TEntity existing, TEntity desired)
        where TEntity : Entity
    {
        desired.Id = existing.Id;
        desired.CreatedAtUtc = existing.CreatedAtUtc;
        desired.UpdatedAtUtc = existing.UpdatedAtUtc;
        desired.VersionNumber = existing.VersionNumber;

        if (existing is AuditableEntity existingAuditable &&
            desired is AuditableEntity desiredAuditable)
        {
            desiredAuditable.CreatedByUserId = existingAuditable.CreatedByUserId;
            desiredAuditable.UpdatedByUserId = existingAuditable.UpdatedByUserId;
        }
    }

    private static CountryProfile[] BuildCountries() =>
    [
        new CountryProfile
        {
            CountryCode = "IN",
            CountryName = "India",
            DefaultCurrencyCode = "INR",
            DefaultCurrencySymbol = "₹",
            DefaultCurrencyDecimalDigits = 2,
            DefaultTimeZoneId = "Asia/Kolkata",
            DefaultLanguageCode = "en",
            PhoneCountryCode = "+91",
            PhoneMinLength = 10,
            PhoneMaxLength = 10,
            DateFormat = "dd/MM/yyyy",
            TimeFormat = "hh:mm tt",
            WeekStartDay = 1,
            FiscalYearStartMonth = 4,
            FiscalYearStartDay = 1,
            DefaultTaxSystemCode = "GST",
            IsActive = true,
            DeletedAtUtc = null
        },
        new CountryProfile
        {
            CountryCode = "KW",
            CountryName = "Kuwait",
            DefaultCurrencyCode = "KWD",
            DefaultCurrencySymbol = "د.ك",
            DefaultCurrencyDecimalDigits = 3,
            DefaultTimeZoneId = "Asia/Kuwait",
            DefaultLanguageCode = "ar",
            PhoneCountryCode = "+965",
            PhoneMinLength = 8,
            PhoneMaxLength = 8,
            DateFormat = "dd/MM/yyyy",
            TimeFormat = "hh:mm tt",
            WeekStartDay = 0,
            FiscalYearStartMonth = 1,
            FiscalYearStartDay = 1,
            DefaultTaxSystemCode = null,
            IsActive = true,
            DeletedAtUtc = null
        }
    ];

    private static Language[] BuildLanguages() =>
    [
        Language("en", "English", "English", false),
        Language("ar", "Arabic", "العربية", true),
        Language("hi", "Hindi", "हिन्दी", false)
    ];

    private static ModuleCatalog[] BuildModules() =>
    [
        Module("CUSTOMERS", "Customers", "Customer profiles, history, notes, loyalty, memberships and packages.", true),
        Module("SERVICES", "Services", "Service categories, translations, pricing, duration and availability.", true),
        Module("APPOINTMENTS", "Appointments", "Appointments, walk-ins, scheduling and service employee assignment.", true),
        Module("POS", "Point of Sale", "Combined billing, payments, discounts, refunds, tips and invoice processing.", true),
        Module("PRODUCTS", "Products", "Retail product catalog, translations and barcodes.", false),
        Module("INVENTORY", "Inventory", "Inventory balances, movements, adjustments and transfers.", false),
        Module("PURCHASE", "Purchase", "Suppliers and purchase-order processing.", false),
        Module("EMPLOYEES", "Employees", "Employee profiles, branches, skills and schedules.", true),
        Module("ATTENDANCE", "Attendance", "Employee attendance, shifts and time-off records.", false),
        Module("COMMISSION", "Commission", "Service and product commission rules and earnings.", false),
        Module("PAYROLL", "Payroll", "Payroll periods, entries, approvals and payment tracking.", false),
        Module("LOYALTY", "Loyalty", "Customer loyalty accounts and immutable point transactions.", false),
        Module("MEMBERSHIP", "Membership", "Membership plans and customer memberships.", false),
        Module("PACKAGES", "Packages", "Service packages, balances and usage ledgers.", false),
        Module("REPORTS", "Reports", "Sales, tax, employee, inventory and branch reports.", false),
        Module("MULTI_BRANCH", "Multi Branch", "Central branch control, access and comparison.", false),
        Module("MARKETING", "Marketing", "Campaigns, promotions, birthdays and customer targeting.", false),
        Module("WHATSAPP", "WhatsApp", "WhatsApp notification and campaign delivery.", false),
        Module("SMS", "SMS", "SMS notification and campaign delivery.", false),
        Module("CUSTOMER_APP", "Customer App", "Customer mobile booking and account experience.", false),
        Module("OWNER_APP", "Owner App", "Owner mobile dashboard and alerts.", false),
        Module("ONLINE_BOOKING", "Online Booking", "Customer self-service appointment booking.", false)
    ];

    private static ModuleDependencyDefinition[] BuildModuleDependencies() =>
    [
        Dependency("APPOINTMENTS", "CUSTOMERS"),
        Dependency("APPOINTMENTS", "SERVICES"),
        Dependency("APPOINTMENTS", "EMPLOYEES"),
        Dependency("POS", "SERVICES"),
        Dependency("INVENTORY", "PRODUCTS"),
        Dependency("PURCHASE", "INVENTORY"),
        Dependency("PURCHASE", "PRODUCTS"),
        Dependency("ATTENDANCE", "EMPLOYEES"),
        Dependency("COMMISSION", "EMPLOYEES"),
        Dependency("COMMISSION", "POS"),
        Dependency("PAYROLL", "EMPLOYEES"),
        Dependency("PAYROLL", "ATTENDANCE"),
        Dependency("LOYALTY", "CUSTOMERS"),
        Dependency("LOYALTY", "POS"),
        Dependency("MEMBERSHIP", "CUSTOMERS"),
        Dependency("MEMBERSHIP", "POS"),
        Dependency("PACKAGES", "CUSTOMERS"),
        Dependency("PACKAGES", "SERVICES"),
        Dependency("PACKAGES", "POS"),
        Dependency("REPORTS", "POS"),
        Dependency("MARKETING", "CUSTOMERS"),
        Dependency("WHATSAPP", "MARKETING"),
        Dependency("SMS", "MARKETING"),
        Dependency("CUSTOMER_APP", "CUSTOMERS"),
        Dependency("OWNER_APP", "REPORTS"),
        Dependency("ONLINE_BOOKING", "APPOINTMENTS")
    ];

    private static PaymentMethodCatalog[] BuildPaymentMethods() =>
    [
        PaymentMethod("CASH", "Cash", ["IN", "KW"]),
        PaymentMethod("UPI", "UPI", ["IN"]),
        PaymentMethod("CARD", "Card", ["IN", "KW"]),
        PaymentMethod("WAMD", "WAMD", ["KW"]),
        PaymentMethod("NET_BANKING", "Net Banking", ["IN"]),
        PaymentMethod("WALLET", "Wallet", ["IN"]),
        PaymentMethod("KNET", "KNET", ["KW"]),
        PaymentMethod("VISA", "Visa", ["KW"]),
        PaymentMethod("MASTERCARD", "Mastercard", ["KW"]),
        PaymentMethod("APPLE_PAY", "Apple Pay", ["KW"])
    ];

    private static Permission[] BuildPermissions() =>
    [
        Permission("customers.view", "View customers", "CUSTOMERS", "View customer profiles and visit history."),
        Permission("customers.manage", "Manage customers", "CUSTOMERS", "Create and update customer profiles and notes."),
        Permission("services.view", "View services", "SERVICES", "View service categories, prices and availability."),
        Permission("services.manage", "Manage services", "SERVICES", "Create and update services, translations and branch settings."),
        Permission("appointments.view", "View appointments", "APPOINTMENTS", "View branch appointment and walk-in schedules."),
        Permission("appointments.manage", "Manage appointments", "APPOINTMENTS", "Create and update appointments and visit services."),
        Permission("appointments.assign_employee", "Assign appointment employees", "APPOINTMENTS", "Assign one or multiple employees to a service."),
        Permission("appointments.complete", "Complete appointments", "APPOINTMENTS", "Mark services and appointments as completed."),
        Permission("appointments.cancel", "Cancel appointments", "APPOINTMENTS", "Cancel appointments and record a reason."),
        Permission("pos.view", "View POS", "POS", "View POS sales and invoice details."),
        Permission("pos.create_sale", "Create sales", "POS", "Create and complete POS sales and payments."),
        Permission("pos.apply_discount", "Apply POS discounts", "POS", "Apply permitted manual discounts."),
        Permission("pos.refund", "Refund sales", "POS", "Create approved refunds and refund payments."),
        Permission("pos.void", "Void sales", "POS", "Void eligible sales with audit history."),
        Permission("products.view", "View products", "PRODUCTS", "View retail products and barcodes."),
        Permission("products.manage", "Manage products", "PRODUCTS", "Create and update products, translations and barcodes."),
        Permission("inventory.view", "View inventory", "INVENTORY", "View balances and stock movement history."),
        Permission("inventory.adjust", "Adjust inventory", "INVENTORY", "Create audited stock adjustments."),
        Permission("inventory.transfer", "Transfer inventory", "INVENTORY", "Transfer stock between branches."),
        Permission("purchase.view", "View purchases", "PURCHASE", "View suppliers and purchase orders."),
        Permission("purchase.manage", "Manage purchases", "PURCHASE", "Create and update suppliers and purchase orders."),
        Permission("purchase.approve", "Approve purchases", "PURCHASE", "Approve or reject purchase orders."),
        Permission("purchase.receive", "Receive purchases", "PURCHASE", "Post or void goods receipts and update branch stock through the inventory ledger."),
        Permission("employees.view", "View employees", "EMPLOYEES", "View employee profiles, skills and schedules."),
        Permission("employees.manage", "Manage employees", "EMPLOYEES", "Create and update employees, branches and service skills."),
        Permission("attendance.view", "View attendance", "ATTENDANCE", "View attendance and time-off records."),
        Permission("attendance.manage", "Manage attendance", "ATTENDANCE", "Create and correct attendance with audit history."),
        Permission("commission.view", "View commissions", "COMMISSION", "View employee commission earnings."),
        Permission("commission.manage", "Manage commissions", "COMMISSION", "Create and update commission rules."),
        Permission("payroll.view", "View payroll", "PAYROLL", "View payroll periods and entries."),
        Permission("payroll.manage", "Manage payroll", "PAYROLL", "Prepare and update payroll periods and entries."),
        Permission("payroll.approve", "Approve payroll", "PAYROLL", "Approve and lock payroll periods."),
        Permission("loyalty.view", "View loyalty", "LOYALTY", "View customer loyalty balances and transactions."),
        Permission("loyalty.manage", "Manage loyalty", "LOYALTY", "Configure loyalty rules and customer eligibility."),
        Permission("loyalty.adjust", "Adjust loyalty", "LOYALTY", "Create audited manual loyalty adjustments."),
        Permission("membership.view", "View memberships", "MEMBERSHIP", "View membership plans and customer memberships."),
        Permission("membership.manage", "Manage memberships", "MEMBERSHIP", "Create plans and manage customer memberships."),
        Permission("packages.view", "View packages", "PACKAGES", "View packages, balances and usage."),
        Permission("packages.manage", "Manage packages", "PACKAGES", "Create packages and manage customer package assignments."),
        Permission("reports.view", "View reports", "REPORTS", "View authorized operational and financial reports."),
        Permission("reports.export", "Export reports", "REPORTS", "Export authorized reports."),
        Permission("pos.day_closing_report", "Print POS day closing report", "POS", "View and print the day closing report for the current POS branch."),
        Permission("branches.view", "View branches", "MULTI_BRANCH", "View branch information and access."),
        Permission("branches.manage", "Manage branches", "MULTI_BRANCH", "Create and update branches and branch settings."),
        Permission("marketing.view", "View marketing", "MARKETING", "View campaigns and recipients."),
        Permission("marketing.manage", "Manage marketing", "MARKETING", "Create and update campaigns and targeting rules."),
        Permission("marketing.send", "Send marketing", "MARKETING", "Approve and send campaigns."),
        Permission("settings.modules.manage", "Manage modules", null, "Manage module entitlements and enablement."),
        Permission("settings.currency.manage", "Manage currency settings", null, "Manage salon and branch currency display settings."),
        Permission("settings.tax.manage", "Manage tax settings", null, "Manage effective-dated tax schemes and rates."),
        Permission("settings.payments.manage", "Manage payment settings", null, "Manage salon and branch payment methods."),
        Permission("settings.languages.manage", "Manage language settings", null, "Manage enabled and default salon languages."),
        Permission("settings.branch.manage", "Manage branch settings", "MULTI_BRANCH", "Manage permitted branch overrides."),
        Permission("users.view", "View users", null, "View application users and branch access."),
        Permission("users.manage", "Manage users", null, "Create and update users and branch access."),
        Permission("roles.manage", "Manage roles", null, "Create roles and assign permissions."),
        Permission("audit.view", "View audit logs", null, "View authorized audit and setting-change history.")
    ];

    private static SettingDefinition[] BuildSettingDefinitions() =>
    [
        Setting("pos.cash_register_required", "BOOLEAN", true,
            branchOverridable: true, permission: "settings.branch.manage"),
        Setting("appointments.enabled", "BOOLEAN", true,
            branchOverridable: true, permission: "settings.branch.manage"),
        Setting("employees.availability_enabled", "BOOLEAN", true,
            branchOverridable: true, permission: "settings.branch.manage"),
        Setting("employees.shifts_enabled", "BOOLEAN", true,
            branchOverridable: true, permission: "settings.branch.manage"),
        Setting(
            "appointments.slot_interval_minutes",
            "INTEGER",
            15,
            minimumValue: "5",
            maximumValue: "120",
            branchOverridable: true,
            permission: "appointments.manage"),
        Setting(
            "appointments.reminder_minutes_before",
            "INTEGER",
            60,
            minimumValue: "0",
            maximumValue: "10080",
            branchOverridable: true,
            permission: "appointments.manage"),
        Setting(
            "appointments.allow_walk_in",
            "BOOLEAN",
            true,
            branchOverridable: true,
            permission: "appointments.manage"),
        Setting(
            "online_booking.enabled",
            "BOOLEAN",
            true,
            branchOverridable: true,
            permission: "appointments.manage"),
        Setting(
            "customer_signup.mobile_otp_enabled",
            "BOOLEAN",
            true,
            branchOverridable: false,
            permission: "settings.branch.manage"),
        Setting(
            "customer_signup.activation_code_enabled",
            "BOOLEAN",
            true,
            branchOverridable: false,
            permission: "settings.branch.manage"),
        Setting(
            "online_booking.staff_selection_mode",
            "STRING",
            "OPTIONAL",
            allowedValues: ["REQUIRED", "OPTIONAL", "HIDDEN"],
            branchOverridable: true,
            permission: "appointments.manage"),
        Setting(
            "online_booking.allow_any_employee",
            "BOOLEAN",
            true,
            branchOverridable: true,
            permission: "appointments.manage"),
        Setting(
            "online_booking.payment_mode",
            "STRING",
            "PAY_AT_SALON",
            allowedValues: ["PAY_AT_SALON", "ONLINE", "BOTH"],
            branchOverridable: true,
            permission: "settings.payments.manage"),
        Setting(
            "online_booking.deposit_type",
            "STRING",
            "NONE",
            allowedValues: ["NONE", "PERCENTAGE", "FIXED"],
            branchOverridable: true,
            permission: "settings.payments.manage"),
        Setting(
            "online_booking.deposit_value",
            "DECIMAL",
            0m,
            minimumValue: "0",
            maximumValue: "1000000",
            branchOverridable: true,
            permission: "settings.payments.manage"),
        Setting(
            "online_booking.confirmation_mode",
            "STRING",
            "AUTOMATIC",
            allowedValues: ["AUTOMATIC", "APPROVAL_REQUIRED"],
            branchOverridable: true,
            permission: "appointments.manage"),
        Setting(
            "online_booking.minimum_notice_minutes",
            "INTEGER",
            0,
            minimumValue: "0",
            maximumValue: "43200",
            branchOverridable: true,
            permission: "appointments.manage"),
        Setting(
            "online_booking.maximum_advance_days",
            "INTEGER",
            90,
            minimumValue: "1",
            maximumValue: "730",
            branchOverridable: true,
            permission: "appointments.manage"),
        Setting(
            "online_booking.cancellation_notice_minutes",
            "INTEGER",
            0,
            minimumValue: "0",
            maximumValue: "43200",
            branchOverridable: true,
            permission: "appointments.manage"),
        Setting(
            "online_booking.reschedule_notice_minutes",
            "INTEGER",
            0,
            minimumValue: "0",
            maximumValue: "43200",
            branchOverridable: true,
            permission: "appointments.manage"),
        Setting(
            "online_booking.coupons_enabled",
            "BOOLEAN",
            true,
            branchOverridable: true,
            permission: "marketing.manage"),
        Setting(
            "online_booking.loyalty_enabled",
            "BOOLEAN",
            true,
            branchOverridable: true,
            permission: "loyalty.manage"),
        Setting(
            "services.max_employees_per_service",
            "INTEGER",
            5,
            minimumValue: "1",
            maximumValue: "20",
            branchOverridable: true,
            permission: "services.manage"),
        Setting(
            "services.default_contribution_method",
            "STRING",
            "PERCENTAGE",
            allowedValues: ["PERCENTAGE", "ROLE_BASED", "INDIVIDUAL"],
            branchOverridable: true,
            permission: "services.manage"),
        Setting(
            "pos.allow_split_payment",
            "BOOLEAN",
            true,
            branchOverridable: true,
            permission: "pos.create_sale"),
        Setting(
            "pos.allow_tips",
            "BOOLEAN",
            true,
            branchOverridable: true,
            permission: "pos.create_sale"),
        Setting(
            "pos.allow_manual_discount",
            "BOOLEAN",
            true,
            branchOverridable: true,
            permission: "pos.apply_discount"),
        Setting(
            "pos.discount_reasons",
            "STRING_LIST",
            new[] { "Promotion", "Service recovery", "Staff courtesy" },
            branchOverridable: true,
            permission: "pos.apply_discount"),
        Setting(
            "pos.max_manual_discount_percent",
            "DECIMAL",
            100m,
            minimumValue: "0",
            maximumValue: "100",
            branchOverridable: true,
            permission: "pos.apply_discount"),
        Setting(
            "inventory.allow_negative_stock",
            "BOOLEAN",
            false,
            branchOverridable: true,
            permission: "inventory.adjust"),
        Setting(
            "inventory.low_stock_alert_enabled",
            "BOOLEAN",
            true,
            branchOverridable: true,
            permission: "inventory.adjust"),
        Setting(
            "notifications.default_channel",
            "STRING",
            "WHATSAPP",
            allowedValues: ["WHATSAPP", "SMS", "PUSH", "EMAIL"],
            branchOverridable: true,
            permission: "marketing.manage"),
        Setting(
            "notifications.appointment_reminders_enabled",
            "BOOLEAN",
            true,
            branchOverridable: true,
            permission: "appointments.manage")
    ];

    private static Language Language(string code, string name, string nativeName, bool isRightToLeft) =>
        new()
        {
            Code = code,
            Name = name,
            NativeName = nativeName,
            IsRightToLeft = isRightToLeft,
            IsActive = true,
            DeletedAtUtc = null
        };

    private static ModuleCatalog Module(string code, string name, string description, bool isCore) =>
        new()
        {
            Code = code,
            Name = name,
            Description = description,
            IsCore = isCore,
            ParentModuleId = null,
            IsActive = true,
            DeletedAtUtc = null
        };

    private static ModuleDependencyDefinition Dependency(string moduleCode, string dependsOnModuleCode) =>
        new(moduleCode, dependsOnModuleCode);

    private static PaymentMethodCatalog PaymentMethod(
        string code,
        string name,
        string[] supportedCountryCodes) =>
        new()
        {
            Code = code,
            Name = name,
            SupportedCountryCodesJson = JsonSerializer.Serialize(supportedCountryCodes),
            IsActive = true,
            DeletedAtUtc = null
        };

    private static Permission Permission(
        string code,
        string name,
        string? moduleCode,
        string description) =>
        new()
        {
            Code = code,
            Name = name,
            ModuleCode = moduleCode,
            Description = description,
            IsActive = true,
            DeletedAtUtc = null
        };

    private static SettingDefinition Setting(
        string key,
        string dataType,
        object defaultValue,
        string? minimumValue = null,
        string? maximumValue = null,
        string[]? allowedValues = null,
        bool branchOverridable = false,
        string? permission = null) =>
        new()
        {
            Key = key,
            DataType = dataType,
            DefaultValueJson = JsonSerializer.Serialize(defaultValue),
            MinimumValue = minimumValue,
            MaximumValue = maximumValue,
            AllowedValuesJson = allowedValues is null
                ? null
                : JsonSerializer.Serialize(allowedValues),
            IsBranchOverridable = branchOverridable,
            RequiredPermissionCode = permission,
            IsActive = true,
            DeletedAtUtc = null
        };
    private sealed record SeedOperationResult(int Added, int Updated);
    private sealed record ModuleDependencyDefinition(string ModuleCode, string DependsOnModuleCode);
}

public sealed record FoundationSeedResult(
    int Added,
    int Updated,
    int Countries,
    int Languages,
    int Modules,
    int ModuleDependencies,
    int PaymentMethods,
    int Permissions,
    int SettingDefinitions);

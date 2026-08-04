using KaifacSalon.Application.Common.Security;
using KaifacSalon.Application.Features.Administration;
using KaifacSalon.Application.Features.Appointments;
using KaifacSalon.Application.Features.Authentication;
using KaifacSalon.Application.Features.CustomerBenefits;
using KaifacSalon.Application.Features.Customers;
using KaifacSalon.Application.Features.CustomerApp;
using KaifacSalon.Application.Features.Employees;
using KaifacSalon.Application.Features.EmployeeOperations;
using KaifacSalon.Application.Features.InitialSetup;
using KaifacSalon.Application.Features.Inventory;
using KaifacSalon.Application.Features.Loyalty;
using KaifacSalon.Application.Features.Products;
using KaifacSalon.Application.Features.Reports;
using KaifacSalon.Application.Features.Pos;
using KaifacSalon.Application.Features.ServicePackages;
using KaifacSalon.Application.Features.Services;
using KaifacSalon.Infrastructure.Features.Administration;
using KaifacSalon.Infrastructure.Features.Appointments;
using KaifacSalon.Infrastructure.Features.Authentication;
using KaifacSalon.Infrastructure.Features.CustomerBenefits;
using KaifacSalon.Infrastructure.Features.Customers;
using KaifacSalon.Infrastructure.Features.CustomerApp;
using KaifacSalon.Infrastructure.Features.Employees;
using KaifacSalon.Infrastructure.Features.EmployeeOperations;
using KaifacSalon.Infrastructure.Features.InitialSetup;
using KaifacSalon.Infrastructure.Features.Inventory;
using KaifacSalon.Infrastructure.Features.Loyalty;
using KaifacSalon.Infrastructure.Features.Products;
using KaifacSalon.Infrastructure.Features.Reports;
using KaifacSalon.Infrastructure.Features.Pos;
using KaifacSalon.Infrastructure.Features.ServicePackages;
using KaifacSalon.Infrastructure.Features.Services;
using KaifacSalon.Infrastructure.Persistence;
using KaifacSalon.Infrastructure.Persistence.Seeding;
using KaifacSalon.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KaifacSalon.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "SQL Server connection string 'ConnectionStrings:DefaultConnection' is not configured. Copy .env.example to .env and update the server name if required.");
        }

        services.AddScoped<ProductBarcodeInvariantInterceptor>();
        services.AddDbContext<KaifacSalonDbContext>((serviceProvider, options) =>
            options
                .UseSqlServer(
                    connectionString,
                    sqlServer =>
                    {
                        sqlServer.EnableRetryOnFailure(
                            maxRetryCount: 5,
                            maxRetryDelay: TimeSpan.FromSeconds(10),
                            errorNumbersToAdd: null);
                        sqlServer.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                    })
                .AddInterceptors(
                    serviceProvider.GetRequiredService<ProductBarcodeInvariantInterceptor>()));

        services.AddScoped<FoundationDataSeeder>();
        services.AddScoped<MultiBranchSmokeSeeder>();
        services.AddScoped<IInitialSetupService, InitialSetupService>();
        services.AddScoped<IAuthenticationService, AuthenticationService>();
        services.AddScoped<AdministrationManagementService>();
        services.AddScoped<AdministrationOverviewReader>();
        services.AddScoped<BranchLifecycleAdministrationService>();
        services.AddScoped<AdministrationIntegrityService>();
        services.AddScoped<SalonSettingsPermissionAdministrationService>();
        services.AddScoped<AdministrationSelfLockoutService>();
        services.AddScoped<IAdministrationManagementService>(provider =>
            provider.GetRequiredService<AdministrationSelfLockoutService>());
        services.AddScoped<FoundationSettingsManagementService>();
        services.AddScoped<SafeFoundationSettingsManagementService>();
        services.AddScoped<FoundationSettingsIntegrityService>();
        services.AddScoped<IFoundationSettingsManagementService>(provider =>
            provider.GetRequiredService<FoundationSettingsIntegrityService>());
        services.AddScoped<IServiceManagementService, ServiceManagementService>();
        services.AddScoped<ScopedServicePackageManagementService>();
        services.AddScoped<IServicePackageManagementService, TransactionalServicePackageManagementService>();
        services.AddScoped<ICustomerManagementService, CustomerManagementService>();
        services.AddScoped<ICustomerCatalogService, CustomerCatalogService>();
        services.AddScoped<ICustomerActivationService, CustomerActivationService>();
        services.AddScoped<ICustomerProfileService, CustomerProfileService>();
        services.AddScoped<ICustomerBookingService, CustomerBookingService>();
        services.AddScoped<ICustomerIdentityResolver, CustomerIdentityResolver>();
        services.AddScoped<ICustomerBenefitService, CustomerBenefitService>();
        services.AddScoped<ICustomerLoyaltyService, CustomerLoyaltyService>();
        services.AddScoped<ICustomerNotificationService, CustomerNotificationService>();
        services.AddScoped<ICustomerAccountService, CustomerAccountService>();
        services.AddScoped<ICustomerPreferenceService, CustomerPreferenceService>();
        services.AddScoped<ICustomerOfferService, CustomerOfferService>();
        services.AddScoped<MembershipPlanAccessService>();
        services.AddScoped<IMembershipPlanManagementService, MembershipPlanManagementService>();
        services.AddScoped<MembershipSubscriptionManagementService>();
        services.AddScoped<ScopedMembershipSubscriptionManagementService>();
        services.AddScoped<IMembershipSubscriptionManagementService, TransactionalMembershipSubscriptionService>();
        services.AddScoped<LoyaltyManagementService>();
        services.AddScoped<ILoyaltyManagementService, ScopedLoyaltyManagementService>();
        services.AddScoped<AppointmentAccessService>();
        services.AddScoped<AppointmentRuntimeResolver>();
        services.AddScoped<AppointmentSchedulingService>();
        services.AddScoped<IAppointmentManagementService, AppointmentManagementService>();
        services.AddScoped<IAppointmentAvailabilityService, AppointmentAvailabilityService>();
        services.AddScoped<EmployeeManagementService>();
        services.AddScoped<IEmployeeManagementService, GuardedEmployeeManagementService>();
        services.AddScoped<AttendanceAccessService>();
        services.AddScoped<IAttendanceManagementService, AttendanceManagementService>();
        services.AddScoped<ICommissionManagementService, CommissionManagementService>();
        services.AddScoped<IPayrollManagementService, PayrollManagementService>();
        services.AddScoped<ProductManagementService>();
        services.AddScoped<IProductManagementService, GuardedProductManagementService>();
        services.AddScoped<InventoryAccessService>();
        services.AddScoped<InventoryRuntimeResolver>();
        services.AddScoped<StockLedgerService>();
        services.AddScoped<PosAccessService>();
        services.AddScoped<PosBranchRuntimeResolver>();
        services.AddScoped<PosWorkspaceReader>();
        services.AddScoped<PosSalePricingService>();
        services.AddScoped<PosDocumentNumberService>();
        services.AddScoped<PosBenefitPostingService>();
        services.AddScoped<PosInvoiceReader>();
        services.AddScoped<PosReturnService>();
        services.AddScoped<IPosManagementService, PosManagementService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IInventoryWorkspaceOptionsService, InventoryWorkspaceOptionsService>();
        services.AddScoped<PurchaseManagementService>();
        services.AddScoped<GuardedPurchaseManagementService>();
        services.AddScoped<IPurchaseManagementService, StockTrackedPurchaseManagementService>();
        services.AddScoped<InventoryManagementService>();
        services.AddScoped<IInventoryManagementService, GuardedInventoryManagementService>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();

        return services;
    }
}

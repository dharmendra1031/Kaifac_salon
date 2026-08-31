using Salon.Application.Common.Security;
using Salon.Application.Features.Administration;
using Salon.Application.Features.Appointments;
using Salon.Application.Features.Authentication;
using Salon.Application.Features.CustomerBenefits;
using Salon.Application.Features.Customers;
using Salon.Application.Features.CustomerApp;
using Salon.Application.Features.Employees;
using Salon.Application.Features.EmployeeOperations;
using Salon.Application.Features.InitialSetup;
using Salon.Application.Features.Inventory;
using Salon.Application.Features.Loyalty;
using Salon.Application.Features.Products;
using Salon.Application.Features.Reports;
using Salon.Application.Features.Pos;
using Salon.Application.Features.ServicePackages;
using Salon.Application.Features.Services;
using Salon.Infrastructure.Features.Administration;
using Salon.Infrastructure.Features.Appointments;
using Salon.Infrastructure.Features.Authentication;
using Salon.Infrastructure.Features.CustomerBenefits;
using Salon.Infrastructure.Features.Customers;
using Salon.Infrastructure.Features.CustomerApp;
using Salon.Infrastructure.Features.Employees;
using Salon.Infrastructure.Features.EmployeeOperations;
using Salon.Infrastructure.Features.InitialSetup;
using Salon.Infrastructure.Features.Inventory;
using Salon.Infrastructure.Features.Loyalty;
using Salon.Infrastructure.Features.Products;
using Salon.Infrastructure.Features.Reports;
using Salon.Infrastructure.Features.Pos;
using Salon.Infrastructure.Features.ServicePackages;
using Salon.Infrastructure.Features.Services;
using Salon.Infrastructure.Persistence;
using Salon.Infrastructure.Persistence.Seeding;
using Salon.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Salon.Infrastructure;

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
        services.AddScoped<AuthVersionSaveChangesInterceptor>();
        services.AddDbContext<SalonDbContext>((serviceProvider, options) =>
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
                    serviceProvider.GetRequiredService<ProductBarcodeInvariantInterceptor>(),
                    serviceProvider.GetRequiredService<AuthVersionSaveChangesInterceptor>()));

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
        services.AddScoped<CustomerManagementService>();
        services.AddScoped<ICustomerManagementService, AppointmentAwareCustomerManagementService>();
        services.AddScoped<ICustomerCatalogService, CustomerCatalogService>();
        services.AddScoped<ICustomerActivationService, CustomerActivationService>();
        services.AddScoped<ICustomerSignupService, CustomerSignupService>();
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
        services.AddScoped<IPosCashRegisterService, PosCashRegisterService>();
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

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Salon.Application.Abstractions;
using Salon.Application.Features.Services;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Services;
using Salon.Infrastructure.Persistence;
using Xunit;

namespace Salon.Security.Tests;

public sealed class ServiceBranchPricePersistenceTests
{
    [Fact]
    public async Task ServiceSavePersistsBaseAndCustomPricesAcrossBranches()
    {
        var database = $"Keifac_ServicePrice_Test_{DateTime.UtcNow:yyyyMMddHHmmssfff}_{Environment.ProcessId}";
        var serverConnection = Environment.GetEnvironmentVariable("SALON_TEST_SQL_CONNECTION");
        if (string.IsNullOrWhiteSpace(serverConnection))
        {
            if (!OperatingSystem.IsWindows())
                throw new InvalidOperationException("Set SALON_TEST_SQL_CONNECTION for SQL integration tests.");

            serverConnection = @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";
        }

        var builder = new SqlConnectionStringBuilder(serverConnection) { InitialCatalog = database };
        var options = new DbContextOptionsBuilder<SalonDbContext>()
            .UseSqlServer(builder.ConnectionString).Options;

        await WaitForSqlServerAsync(serverConnection);
        await using var db = new SalonDbContext(options);
        var databaseCreated = false;
        try
        {
            await db.Database.EnsureCreatedAsync();
            databaseCreated = true;
            var country = new CountryProfile
            {
                CountryCode = "KW", CountryName = "Kuwait", DefaultCurrencyCode = "KWD",
                DefaultCurrencySymbol = "KD", DefaultCurrencyDecimalDigits = 3,
                DefaultTimeZoneId = "Asia/Kuwait", DefaultLanguageCode = "en",
                PhoneCountryCode = "+965", DateFormat = "dd/MM/yyyy", TimeFormat = "HH:mm"
            };
            var salon = new Salon.Domain.Entities.Salon
            {
                CountryProfile = country, Code = "TEST", Name = "Test Salon"
            };
            salon.Settings = new SalonSettings
            {
                Salon = salon, CountryCode = "KW", CurrencyCode = "KWD", CurrencySymbol = "KD",
                CurrencyDecimalDigits = 3, TimeZoneId = "Asia/Kuwait", DefaultLanguageCode = "en",
                DateFormat = "dd/MM/yyyy", TimeFormat = "HH:mm", InvoiceRoundingMode = "HALF_UP"
            };
            var branchA = Branch(salon, "A");
            var branchB = Branch(salon, "B");
            var category = new ServiceCategory
            {
                Salon = salon, Code = "1", NameEnglish = "Hair", NameArabic = "Hair"
            };
            var user = new AppUser
            {
                Salon = salon, FullName = "Test Manager", PasswordHash = "test-only",
                UserType = "ADMIN"
            };
            var role = new Role { Salon = salon, Code = "MANAGER", Name = "Manager" };
            role.Permissions.Add(new RolePermission
            {
                Role = role, Permission = new Permission { Code = ServicePermissionCodes.View, Name = "View services" }
            });
            role.Permissions.Add(new RolePermission
            {
                Role = role, Permission = new Permission { Code = ServicePermissionCodes.Manage, Name = "Manage services" }
            });
            db.AddRange(salon, branchA, branchB, category, user, role);
            await db.SaveChangesAsync();
            db.UserRoleAssignments.Add(new UserRoleAssignment
            {
                UserId = user.Id, RoleId = role.Id, SalonId = salon.Id,
                ScopeType = "SALON", ScopeId = salon.Id
            });
            await db.SaveChangesAsync();

            var context = new TestCurrentUser(user.Id, salon.Id, branchA.Id);
            var serviceManager = new ServiceManagementService(db, context);
            var created = await serviceManager.CreateServiceAsync(new CreateSalonServiceCommand(
                category.Id, "1", "Haircut", "Haircut", null, null, null, 30, 12m, 0,
                [branchA.Id, branchB.Id], [new ServiceBranchPrice(branchB.Id, 15m)]));

            db.ChangeTracker.Clear();
            var saved = await db.Services.AsNoTracking()
                .Include(item => item.BranchAvailability)
                .Include(item => item.BranchPriceOverrides)
                .SingleAsync(item => item.Id == created.Id);
            Assert.Equal(12m, saved.Price);
            Assert.Equal(2, saved.BranchAvailability.Count);
            var custom = Assert.Single(saved.BranchPriceOverrides);
            Assert.Equal(branchB.Id, custom.BranchId);
            Assert.Equal(15m, custom.Price);

            var updated = await serviceManager.UpdateServiceAsync(new UpdateSalonServiceCommand(
                created.Id, category.Id, created.Code, "Haircut", "Haircut", null, null, null,
                30, 13m, 0, [branchA.Id, branchB.Id], created.VersionNumber,
                [new ServiceBranchPrice(branchB.Id, 15m)]));
            Assert.Equal(13m, updated.Price);
            Assert.Equal(15m, Assert.Single(updated.BranchPrices).Price);

            var inherited = await serviceManager.UpdateServiceAsync(new UpdateSalonServiceCommand(
                created.Id, category.Id, created.Code, "Haircut", "Haircut", null, null, null,
                30, 13m, 0, [branchA.Id, branchB.Id], updated.VersionNumber, []));
            Assert.Empty(inherited.BranchPrices);
            db.ChangeTracker.Clear();
            var overrideAfterReset = await db.BranchServicePriceOverrides.AsNoTracking()
                .SingleAsync(item => item.ServiceId == created.Id);
            Assert.False(overrideAfterReset.IsActive);
        }
        finally
        {
            Assert.StartsWith("Keifac_ServicePrice_Test_", database);
            if (databaseCreated)
                await db.Database.EnsureDeletedAsync();
        }
    }

    private static async Task WaitForSqlServerAsync(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString) { InitialCatalog = "master" };
        for (var attempt = 0; attempt < 30; attempt++)
        {
            try
            {
                await using var connection = new SqlConnection(builder.ConnectionString);
                await connection.OpenAsync();
                return;
            }
            catch (SqlException) when (attempt < 29)
            {
                await Task.Delay(TimeSpan.FromSeconds(2));
            }
        }

        throw new InvalidOperationException("Test SQL Server was not available.");
    }

    private static Branch Branch(Salon.Domain.Entities.Salon salon, string code)
    {
        var branch = new Branch
        {
            Salon = salon, Code = code, Name = $"Branch {code}", TimeZoneId = "Asia/Kuwait"
        };
        branch.Settings = new BranchSettings { Branch = branch };
        return branch;
    }

    private sealed record TestCurrentUser(long Id, long CurrentSalonId, long CurrentBranchId) : ICurrentUserContext
    {
        public long? UserId => Id;
        public long? SalonId => CurrentSalonId;
        public long? BranchId => CurrentBranchId;
        public bool IsAuthenticated => true;
    }
}

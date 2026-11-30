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
            var branchC = Branch(salon, "C");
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
            db.AddRange(salon, branchA, branchB, branchC, category, user, role);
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

            // A selected branch must not lose a service while it has a future booking.
            // Otherwise appointment checkout would reject the now-unassigned service.
            var bookingStart = DateTime.UtcNow.AddDays(2);
            var bookingCustomer = new Customer
            {
                SalonId = salon.Id,
                Code = "BOOKING-CUSTOMER",
                FullName = "Booking Test Customer",
                MobileNormalized = "55500001"
            };
            db.Add(bookingCustomer);
            await db.SaveChangesAsync();
            var appointment = new SalonAppointment
            {
                SalonId = salon.Id,
                BranchId = branchB.Id,
                AppointmentNumber = "BOOKING-TEST-1",
                CustomerId = bookingCustomer.Id,
                Source = AppointmentSources.Admin,
                Status = AppointmentStatuses.Booked,
                LocalAppointmentDate = DateOnly.FromDateTime(bookingStart.AddHours(3)),
                StartAtUtc = bookingStart,
                EndAtUtc = bookingStart.AddMinutes(30),
                TimeZoneIdSnapshot = "Asia/Kuwait",
                LocalStartTimeSnapshot = TimeOnly.FromDateTime(bookingStart.AddHours(3)),
                LocalEndTimeSnapshot = TimeOnly.FromDateTime(bookingStart.AddHours(3).AddMinutes(30)),
                Services =
                [
                    new AppointmentService
                    {
                        SalonId = salon.Id,
                        ServiceId = created.Id,
                        ServiceCodeSnapshot = created.Code,
                        ServiceNameEnglishSnapshot = "Haircut",
                        ServiceNameArabicSnapshot = "Haircut",
                        DurationMinutesSnapshot = 30,
                        UnitPriceSnapshot = 15m,
                        LineStartAtUtc = bookingStart,
                        LineEndAtUtc = bookingStart.AddMinutes(30),
                        Status = AppointmentServiceStatuses.Pending
                    }
                ]
            };
            db.Set<SalonAppointment>().Add(appointment);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            await Assert.ThrowsAsync<ServiceManagementConflictException>(() =>
                serviceManager.UpdateServiceAsync(new UpdateSalonServiceCommand(
                    created.Id, category.Id, created.Code, "Haircut", "Haircut",
                    null, null, null, 30, 12m, 0, [branchA.Id],
                    created.VersionNumber, [])));
            Assert.True((await db.Set<BranchServiceAvailability>().AsNoTracking()
                .SingleAsync(a => a.ServiceId == created.Id && a.BranchId == branchB.Id)).IsActive);

            // A service master already assigned to A/B must be reused in C.
            // Branch-local name checks previously allowed both duplicates below.
            await Assert.ThrowsAsync<ServiceManagementConflictException>(() =>
                serviceManager.CreateServiceAsync(new CreateSalonServiceCommand(
                    category.Id, "AUTO", "Haircut", "Different Arabic", null, null, null,
                    30, 14m, 0, [branchC.Id], [])));
            await Assert.ThrowsAsync<ServiceManagementConflictException>(() =>
                serviceManager.CreateServiceAsync(new CreateSalonServiceCommand(
                    category.Id, "AUTO", "Another Haircut", "Haircut", null, null, null,
                    30, 14m, 0, [branchC.Id], [])));

            // Renaming an unrelated branch-C service to the salon's Haircut
            // must also be blocked without corrupting the tracked entity.
            var distinct = await serviceManager.CreateServiceAsync(new CreateSalonServiceCommand(
                category.Id, "AUTO", "Massage", "Massage", null, null, null,
                30, 14m, 0, [branchC.Id], []));
            await Assert.ThrowsAsync<ServiceManagementConflictException>(() =>
                serviceManager.UpdateServiceAsync(new UpdateSalonServiceCommand(
                    distinct.Id, category.Id, distinct.Code, "Haircut", "Massage",
                    null, null, null, 30, 14m, 0, [branchC.Id],
                    distinct.VersionNumber, [])));
            Assert.Equal("Massage", (await db.Services.AsNoTracking()
                .SingleAsync(item => item.Id == distinct.Id)).NameEnglish);

            // Retired duplicates remain as history anchors and must not reappear in POS.
            var retired = new SalonService
            {
                SalonId = salon.Id, ServiceCategoryId = category.Id, Code = "RETIRED-HAIR",
                NameEnglish = "Haircut", NameArabic = "Haircut", DurationMinutes = 30,
                Price = 14m, IsActive = false,
                BranchAvailability =
                [
                    new BranchServiceAvailability { SalonId = salon.Id, BranchId = branchC.Id }
                ]
            };
            db.Services.Add(retired);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            await Assert.ThrowsAsync<ServiceManagementConflictException>(() =>
                serviceManager.ChangeServiceStatusAsync(new ChangeSalonServiceStatusCommand(
                    retired.Id, true, retired.VersionNumber)));
            Assert.False((await db.Services.AsNoTracking()
                .SingleAsync(item => item.Id == retired.Id)).IsActive);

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

            var existingAssignment = await db.Set<BranchServiceAvailability>().SingleAsync(
                item => item.ServiceId == created.Id && item.BranchId == branchB.Id);
            existingAssignment.IsActive = false;
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var updated = await serviceManager.UpdateServiceAsync(new UpdateSalonServiceCommand(
                created.Id, category.Id, created.Code, "Haircut", "Haircut", null, null, null,
                30, 13m, 0, [branchA.Id, branchB.Id], created.VersionNumber,
                [new ServiceBranchPrice(branchB.Id, 15m)]));
            Assert.Equal(13m, updated.Price);
            Assert.Equal(15m, Assert.Single(updated.BranchPrices).Price);
            Assert.Contains(branchB.Id, updated.BranchIds);
            var reactivatedAssignment = await db.Set<BranchServiceAvailability>().AsNoTracking().SingleAsync(
                item => item.ServiceId == created.Id && item.BranchId == branchB.Id);
            Assert.Equal(existingAssignment.Id, reactivatedAssignment.Id);
            Assert.True(reactivatedAssignment.IsActive);

            var inherited = await serviceManager.UpdateServiceAsync(new UpdateSalonServiceCommand(
                created.Id, category.Id, created.Code, "Haircut", "Haircut", null, null, null,
                30, 13m, 0, [branchA.Id, branchB.Id], updated.VersionNumber, []));
            Assert.Empty(inherited.BranchPrices);
            db.ChangeTracker.Clear();
            var overrideAfterReset = await db.BranchServicePriceOverrides.AsNoTracking()
                .SingleAsync(item => item.ServiceId == created.Id);
            Assert.False(overrideAfterReset.IsActive);

            var manager = new AppUser
            {
                SalonId = salon.Id, FullName = "Branch Manager", PasswordHash = "test-only",
                UserType = "ADMIN"
            };
            var branchRole = new Role { SalonId = salon.Id, Code = "BRANCH_MANAGER", Name = "Branch Manager" };
            var permissions = await db.Permissions
                .Where(item => item.Code == ServicePermissionCodes.View || item.Code == ServicePermissionCodes.Manage)
                .ToDictionaryAsync(item => item.Code);
            branchRole.Permissions.Add(new RolePermission { Role = branchRole, Permission = permissions[ServicePermissionCodes.View] });
            branchRole.Permissions.Add(new RolePermission { Role = branchRole, Permission = permissions[ServicePermissionCodes.Manage] });
            db.AddRange(manager, branchRole);
            await db.SaveChangesAsync();

            db.UserBranchAccess.Add(new UserBranchAccess { UserId = manager.Id, BranchId = branchA.Id, IsDefault = true });
            db.UserRoleAssignments.Add(new UserRoleAssignment
            {
                UserId = manager.Id, RoleId = branchRole.Id, SalonId = salon.Id,
                BranchId = branchA.Id, ScopeType = "BRANCH", ScopeId = branchA.Id
            });
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var branchManager = new ServiceManagementService(
                db, new TestCurrentUser(manager.Id, salon.Id, branchA.Id));
            var visible = await branchManager.GetServicesAsync(null, null, false, null);
            Assert.False(visible.CanViewAllBranches);
            Assert.False(visible.CanManageServiceMaster);
            Assert.Equal(new[] { branchA.Id }, Assert.Single(visible.Items).BranchIds);
            Assert.Equal(1, visible.TotalCount);
            Assert.Equal(1, visible.Page);
            Assert.Equal(20, visible.PageSize);

            var secondPage = await branchManager.GetServicesAsync(null, null, false, null, 2, 10);
            Assert.Equal(1, secondPage.TotalCount);
            Assert.Equal(2, secondPage.Page);
            Assert.Equal(10, secondPage.PageSize);
            Assert.Empty(secondPage.Items);

            var searched = await branchManager.GetServicesAsync(
                branchA.Id, category.Id, false, "Haircut", 1, 10);
            Assert.Equal(1, searched.TotalCount);
            Assert.Single(searched.Items);
            await Assert.ThrowsAsync<ServiceManagementNotFoundException>(() =>
                branchManager.GetServicesAsync(branchB.Id, null, false, null, 1, 10));


            await Assert.ThrowsAsync<ServiceManagementNotFoundException>(() =>
                branchManager.UpdateServiceAsync(new UpdateSalonServiceCommand(
                    created.Id, category.Id, created.Code, "Haircut", "Haircut", null, null, null,
                    30, 99m, 0, [branchA.Id, branchB.Id], inherited.VersionNumber, [])));

            var changed = await branchManager.UpdateCurrentBranchPriceAsync(
                new UpdateCurrentBranchServicePriceCommand(created.Id, 19m, inherited.VersionNumber));
            Assert.Equal(branchA.Id, Assert.Single(changed.BranchPrices).BranchId);
            Assert.Equal(19m, Assert.Single(changed.BranchPrices).Price);

            db.ChangeTracker.Clear();
            var savedPrices = await db.BranchServicePriceOverrides.AsNoTracking()
                .Where(item => item.ServiceId == created.Id && item.IsActive)
                .ToArrayAsync();
            Assert.Contains(savedPrices, item => item.BranchId == branchA.Id && item.Price == 19m);
            Assert.DoesNotContain(savedPrices, item => item.BranchId == branchB.Id && item.IsActive);

            for (var index = 1; index <= 11; index++)
            {
                await serviceManager.CreateServiceAsync(new CreateSalonServiceCommand(
                    category.Id, "AUTO", $"Service {index}", $"Service {index}",
                    null, null, null, 30, 12m, index, [branchA.Id], []));
            }

            db.ChangeTracker.Clear();
            var firstTen = await branchManager.GetServicesAsync(null, null, false, null, 1, 10);
            var remaining = await branchManager.GetServicesAsync(null, null, false, null, 2, 10);
            Assert.Equal(12, firstTen.TotalCount);
            Assert.Equal(12, remaining.TotalCount);
            Assert.Equal(10, firstTen.Items.Count);
            Assert.Equal(2, remaining.Items.Count);
            Assert.Empty(firstTen.Items.Select(item => item.Id)
                .Intersect(remaining.Items.Select(item => item.Id)));
            Assert.All(remaining.Items, item => Assert.Equal(new[] { branchA.Id }, item.BranchIds));

            // Seed a realistic catalog in one batch so paging runs against SQL, not an in-memory list.
            var additionalServices = Enumerable.Range(12, 488).Select(index => new SalonService
            {
                SalonId = salon.Id,
                ServiceCategoryId = category.Id,
                Code = $"PAGE-{index:000}",
                NameEnglish = $"Catalog Service {index:000}",
                NameArabic = $"Catalog Service {index:000}",
                DurationMinutes = 30,
                Price = 12m,
                DisplayOrder = index,
                BranchAvailability =
                [
                    new BranchServiceAvailability { SalonId = salon.Id, BranchId = branchA.Id }
                ]
            }).ToArray();

            var otherBranchServices = Enumerable.Range(1, 7).Select(index => new SalonService
            {
                SalonId = salon.Id,
                ServiceCategoryId = category.Id,
                Code = $"BRANCH-B-{index:000}",
                NameEnglish = $"Other Branch Service {index:000}",
                NameArabic = $"Other Branch Service {index:000}",
                DurationMinutes = 30,
                Price = 20m,
                DisplayOrder = index,
                BranchAvailability =
                [
                    new BranchServiceAvailability { SalonId = salon.Id, BranchId = branchB.Id }
                ]
            }).ToArray();

            db.Services.AddRange(additionalServices.Concat(otherBranchServices));
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var pageIds = new HashSet<long>();
            for (var page = 1; page <= 5; page++)
            {
                var result = await branchManager.GetServicesAsync(null, null, false, null, page, 100);
                Assert.Equal(500, result.TotalCount);
                Assert.Equal(100, result.Items.Count);
                Assert.All(result.Items, item => Assert.Equal(new[] { branchA.Id }, item.BranchIds));
                foreach (var item in result.Items)
                    Assert.True(pageIds.Add(item.Id), $"Service {item.Id} appeared on more than one page.");
            }

            Assert.Equal(500, pageIds.Count);
            var emptyPage = await branchManager.GetServicesAsync(null, null, false, null, 6, 100);
            Assert.Equal(500, emptyPage.TotalCount);
            Assert.Empty(emptyPage.Items);

            var lastTwenty = await branchManager.GetServicesAsync(null, null, false, null, 25, 20);
            Assert.Equal(500, lastTwenty.TotalCount);
            Assert.Equal(20, lastTwenty.Items.Count);

            var lastFifty = await branchManager.GetServicesAsync(null, null, false, null, 10, 50);
            Assert.Equal(500, lastFifty.TotalCount);
            Assert.Equal(50, lastFifty.Items.Count);

            var filtered = await branchManager.GetServicesAsync(
                branchA.Id, category.Id, false, "Catalog Service 250", 1, 10);
            Assert.Equal(1, filtered.TotalCount);
            Assert.Equal("Catalog Service 250", Assert.Single(filtered.Items).NameEnglish);

            var hiddenBranchSearch = await branchManager.GetServicesAsync(
                null, null, false, "Other Branch Service", 1, 10);
            Assert.Equal(0, hiddenBranchSearch.TotalCount);
            Assert.Empty(hiddenBranchSearch.Items);

            // Same display name in a different CATEGORY is a distinct master,
            // even when both services are assigned to the same branch.
            var kidsCategory = new ServiceCategory
            {
                SalonId = salon.Id, Code = "2", NameEnglish = "Kids", NameArabic = "Kids"
            };
            db.ServiceCategories.Add(kidsCategory);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var kidsHaircut = await serviceManager.CreateServiceAsync(new CreateSalonServiceCommand(
                kidsCategory.Id, "AUTO", "Haircut", "Haircut", null, null, null,
                20, 9m, 0, [branchA.Id], []));
            Assert.NotEqual(created.Id, kidsHaircut.Id);
            Assert.Equal(kidsCategory.Id, kidsHaircut.CategoryId);
            Assert.Equal(20, kidsHaircut.DurationMinutes);

            // Within Kids, reuse this master across other branches rather than
            // creating another Haircut service identity.
            await Assert.ThrowsAsync<ServiceManagementConflictException>(() =>
                serviceManager.CreateServiceAsync(new CreateSalonServiceCommand(
                    kidsCategory.Id, "AUTO", "Haircut", "Haircut", null, null, null,
                    20, 9m, 0, [branchC.Id], [])));

            // Switching its category to Hair must not collide with the Hair
            // category's existing shared Haircut master.
            await Assert.ThrowsAsync<ServiceManagementConflictException>(() =>
                serviceManager.UpdateServiceAsync(new UpdateSalonServiceCommand(
                    kidsHaircut.Id, category.Id, kidsHaircut.Code, "Haircut", "Haircut",
                    null, null, null, 20, 9m, 0, [branchA.Id],
                    kidsHaircut.VersionNumber, [])));
            Assert.Equal(kidsCategory.Id, (await db.Services.AsNoTracking()
                .SingleAsync(item => item.Id == kidsHaircut.Id)).ServiceCategoryId);

            // Old live databases contain same-name services on disjoint branches.
            // The release must permit editing those records while stopping new masters.
            var legacyA = new SalonService
            {
                SalonId = salon.Id, ServiceCategoryId = category.Id, Code = "OLD-A",
                NameEnglish = "Legacy Shave", NameArabic = "Legacy Shave",
                DurationMinutes = 30, Price = 10m,
                BranchAvailability =
                [
                    new BranchServiceAvailability { SalonId = salon.Id, BranchId = branchA.Id }
                ]
            };
            var legacyB = new SalonService
            {
                SalonId = salon.Id, ServiceCategoryId = category.Id, Code = "OLD-B",
                NameEnglish = "Legacy Shave", NameArabic = "Legacy Shave",
                DurationMinutes = 30, Price = 20m,
                BranchAvailability =
                [
                    new BranchServiceAvailability { SalonId = salon.Id, BranchId = branchB.Id }
                ]
            };
            db.Services.AddRange(legacyA, legacyB);
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();
            var editedLegacy = await serviceManager.UpdateServiceAsync(
                new UpdateSalonServiceCommand(
                    legacyA.Id, category.Id, legacyA.Code, "Legacy Shave", "Legacy Shave",
                    null, null, null, 30, 11m, 0, [branchA.Id],
                    legacyA.VersionNumber, []));
            Assert.Equal(11m, editedLegacy.Price);
            Assert.Equal(legacyA.Id, editedLegacy.Id);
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

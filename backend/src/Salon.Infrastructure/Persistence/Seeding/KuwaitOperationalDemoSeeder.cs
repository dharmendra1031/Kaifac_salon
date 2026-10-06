using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;
using Salon.Infrastructure.Features.Inventory;

namespace Salon.Infrastructure.Persistence.Seeding;

public sealed class KuwaitOperationalDemoSeeder(
    SalonDbContext db,
    InventoryRuntimeResolver inventoryRuntime,
    StockLedgerService stockLedger)
{
    private readonly SalonDbContext _db = db;
    private readonly InventoryRuntimeResolver _inventoryRuntime = inventoryRuntime;
    private readonly StockLedgerService _stockLedger = stockLedger;

    public async Task<KuwaitOperationalDemoSeedResult> SeedAsync(
        long ownerUserId,
        CancellationToken token = default)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            var owner = await _db.AppUsers
                .Include(item => item.Salon)
                .ThenInclude(item => item.Settings)
                .SingleAsync(item => item.Id == ownerUserId, token);

            if (!string.Equals(owner.Salon.Settings.CountryCode, "KW", StringComparison.Ordinal))
                throw new InvalidOperationException("Operational demo data requires a Kuwait salon.");

            var branches = await _db.Branches
                .Include(item => item.Settings)
                .Where(item => item.SalonId == owner.SalonId && item.IsActive && item.DeletedAtUtc == null)
                .OrderBy(item => item.Id)
                .ToListAsync(token);
            var customers = await _db.Customers
                .Where(item => item.SalonId == owner.SalonId && item.Code.StartsWith("DEMO-C"))
                .OrderBy(item => item.Code)
                .ToListAsync(token);
            var employees = await _db.Employees
                .Where(item => item.SalonId == owner.SalonId && item.Code.StartsWith("DEMO-E"))
                .OrderBy(item => item.Code)
                .ToListAsync(token);
            var services = await _db.Services
                .Where(item => item.SalonId == owner.SalonId && item.IsActive && item.DeletedAtUtc == null)
                .OrderBy(item => item.Code)
                .ToListAsync(token);
            var products = await _db.Products
                .Where(item => item.SalonId == owner.SalonId && item.Code.StartsWith("DEMO-"))
                .OrderBy(item => item.Code)
                .ToListAsync(token);

            if (branches.Count == 0 || customers.Count < 10 || employees.Count == 0 || services.Count == 0)
                throw new InvalidOperationException(
                    "Run the Kuwait master demo seed before operational demo seeding.");

            var paymentMethods = await _db.SalonPaymentMethods
                .Include(item => item.PaymentMethod)
                .Where(item => item.SalonId == owner.SalonId && item.IsEnabled)
                .OrderBy(item => item.DisplayOrder)
                .ToListAsync(token);
            if (paymentMethods.Count == 0)
                throw new InvalidOperationException("At least one enabled payment method is required.");

            await using var transaction = await _db.Database.BeginTransactionAsync(token);

            var benefitResult = await SeedBenefitsAsync(owner, branches, customers, services, token);
            var offerCount = await SeedOffersAsync(owner, branches, services, token);
            var shiftCount = await SeedEmployeeShiftsAsync(owner, branches, employees, token);
            var purchaseResult = await SeedPurchasesAsync(owner, branches, products, token);
            var stockTransactions = await SeedOpeningStockAsync(owner, branches, products, token);
            var attendanceRecords = await SeedAttendanceAsync(owner, branches, employees, token);
            var commissionRule = await EnsureCommissionRuleAsync(owner, token);
            var salesResult = await SeedSalesAsync(
                owner,
                branches,
                customers,
                employees,
                services,
                products,
                paymentMethods,
                commissionRule,
                token);
            var cashRegisterSessions = await SeedCashRegisterHistoryAsync(owner, token);
            var payrollPeriods = await SeedPayrollAsync(owner, employees, token);

            await _db.SaveChangesAsync(token);
            await VerifyCompleteSeedAsync(owner.SalonId, branches.Count, token);
            await transaction.CommitAsync(token);

            return new KuwaitOperationalDemoSeedResult(
                benefitResult.MembershipPlans,
                benefitResult.MembershipSubscriptions,
                benefitResult.LoyaltyAccounts,
                benefitResult.ServicePackages,
                offerCount,
                shiftCount,
                purchaseResult.Suppliers,
                purchaseResult.PurchaseOrders,
                stockTransactions,
                attendanceRecords,
                salesResult.Invoices,
                salesResult.Payments,
                salesResult.Commissions,
                cashRegisterSessions,
                payrollPeriods);
        });
    }

    private async Task<BenefitSeedResult> SeedBenefitsAsync(
        AppUser owner,
        IReadOnlyCollection<Branch> branches,
        IReadOnlyList<Customer> customers,
        IReadOnlyList<SalonService> services,
        CancellationToken token)
    {
        var membershipDefinitions = new[]
        {
            new { Code = "DEMO-GOLD", English = "Gold Membership", Arabic = "العضوية الذهبية", Price = 120m, Days = 365, Discount = 10m },
            new { Code = "DEMO-ELITE", English = "Elite Membership", Arabic = "عضوية النخبة", Price = 220m, Days = 365, Discount = 15m }
        };

        var membershipPlans = await _db.MembershipPlans
            .Where(item => item.SalonId == owner.SalonId && item.Code.StartsWith("DEMO-"))
            .ToDictionaryAsync(item => item.Code, token);
        foreach (var (definition, index) in membershipDefinitions.Select((item, index) => (item, index)))
        {
            if (membershipPlans.ContainsKey(definition.Code))
                continue;

            var plan = new MembershipPlan
            {
                SalonId = owner.SalonId,
                Code = definition.Code,
                NameEnglish = definition.English,
                NameArabic = definition.Arabic,
                DescriptionEnglish = "Local demo membership for end-to-end testing.",
                DescriptionArabic = "عضوية تجريبية للاختبار",
                Price = definition.Price,
                ValidityDays = definition.Days,
                DiscountPercentage = definition.Discount,
                DisplayOrder = index + 1,
                CreatedByUserId = owner.Id
            };
            _db.MembershipPlans.Add(plan);
            membershipPlans.Add(plan.Code, plan);
        }
        await _db.SaveChangesAsync(token);

        foreach (var branch in branches)
        {
            foreach (var plan in membershipPlans.Values)
            {
                if (!await _db.BranchMembershipPlans.AnyAsync(
                        item => item.SalonId == owner.SalonId &&
                                item.BranchId == branch.Id &&
                                item.MembershipPlanId == plan.Id &&
                                item.DeletedAtUtc == null,
                        token))
                {
                    _db.BranchMembershipPlans.Add(new BranchMembershipPlan
                    {
                        SalonId = owner.SalonId,
                        BranchId = branch.Id,
                        MembershipPlanId = plan.Id,
                        CreatedByUserId = owner.Id
                    });
                }
            }
        }
        await _db.SaveChangesAsync(token);

        var subscriptionCount = 0;
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
        var primaryBranch = branches.First();
        for (var index = 0; index < Math.Min(12, customers.Count); index++)
        {
            var customer = customers[index];
            var plan = index % 3 == 0 ? membershipPlans["DEMO-ELITE"] : membershipPlans["DEMO-GOLD"];
            var exists = await _db.MembershipSubscriptions.AnyAsync(
                item => item.SalonId == owner.SalonId &&
                        item.CustomerId == customer.Id &&
                        item.MembershipPlanId == plan.Id &&
                        item.StartDate <= today &&
                        item.ExpiryDate >= today &&
                        item.CancelledAtUtc == null,
                token);
            if (exists)
                continue;

            var start = today.AddDays(-(index + 5));
            _db.MembershipSubscriptions.Add(new MembershipSubscription
            {
                SalonId = owner.SalonId,
                CustomerId = customer.Id,
                MembershipPlanId = plan.Id,
                PurchaseBranchId = primaryBranch.Id,
                PlanCodeSnapshot = plan.Code,
                PlanNameEnglishSnapshot = plan.NameEnglish,
                PlanNameArabicSnapshot = plan.NameArabic,
                PlanPriceSnapshot = plan.Price,
                PurchasedPrice = plan.Price,
                PaidAmount = plan.Price,
                ValidityDaysSnapshot = plan.ValidityDays,
                DiscountPercentageSnapshot = plan.DiscountPercentage,
                PurchaseDate = start,
                StartDate = start,
                ExpiryDate = start.AddDays(plan.ValidityDays - 1),
                CreatedByUserId = owner.Id
            });
            subscriptionCount++;
        }

        var loyaltyCount = 0;
        foreach (var customer in customers.Take(30))
        {
            var account = await _db.LoyaltyAccounts
                .SingleOrDefaultAsync(
                    item => item.SalonId == owner.SalonId && item.CustomerId == customer.Id,
                    token);
            if (account is not null)
                continue;

            var points = 100 + (int)(customer.Id % 6) * 25;
            var now = DateTime.UtcNow.AddDays(-(customer.Id % 15));
            account = new LoyaltyAccount
            {
                SalonId = owner.SalonId,
                CustomerId = customer.Id,
                CurrentPoints = points,
                LastTransactionAtUtc = now,
                CreatedByUserId = owner.Id
            };
            _db.LoyaltyAccounts.Add(account);
            await _db.SaveChangesAsync(token);
            _db.LoyaltyTransactions.Add(new LoyaltyTransaction
            {
                SalonId = owner.SalonId,
                LoyaltyAccountId = account.Id,
                CustomerId = customer.Id,
                BranchId = primaryBranch.Id,
                TransactionType = "ADJUSTMENT",
                PointsDelta = points,
                BalanceBefore = 0,
                BalanceAfter = points,
                SourceType = "MANUAL",
                ReferenceType = "DEMO_SEED",
                ReferenceId = customer.Code,
                Reason = "Opening demo loyalty balance",
                IdempotencyKey = $"DEMO-LOYALTY-{customer.Id}",
                RequestHash = $"demo-loyalty-{customer.Id}",
                OccurredAtUtc = now,
                CreatedAtUtc = now,
                CreatedByUserId = owner.Id
            });
            loyaltyCount++;
        }

        var packageDefinitions = new[]
        {
            new
            {
                Code = "DEMO-HAIR-PACK",
                English = "Hair Essentials",
                Arabic = "باقة أساسيات الشعر",
                Price = 42m,
                Days = 120,
                Items = new[] { ("CUT", 2), ("BLOW", 3) }
            },
            new
            {
                Code = "DEMO-BEAUTY-PACK",
                English = "Beauty Refresh",
                Arabic = "باقة تجديد الجمال",
                Price = 48m,
                Days = 120,
                Items = new[] { ("MANI", 2), ("CLEAN", 2) }
            }
        };
        var packages = await _db.ServicePackages
            .Where(item => item.SalonId == owner.SalonId && item.Code.StartsWith("DEMO-"))
            .ToDictionaryAsync(item => item.Code, token);
        var servicesByCode = services.ToDictionary(item => item.Code, StringComparer.OrdinalIgnoreCase);

        foreach (var (definition, index) in packageDefinitions.Select((item, index) => (item, index)))
        {
            if (!packages.TryGetValue(definition.Code, out var package))
            {
                package = new ServicePackage
                {
                    SalonId = owner.SalonId,
                    Code = definition.Code,
                    NameEnglish = definition.English,
                    NameArabic = definition.Arabic,
                    DescriptionEnglish = "Local demo service package.",
                    DescriptionArabic = "باقة خدمات تجريبية",
                    Price = definition.Price,
                    ValidityDays = definition.Days,
                    DisplayOrder = index + 1,
                    CreatedByUserId = owner.Id
                };
                _db.ServicePackages.Add(package);
                packages.Add(package.Code, package);
                await _db.SaveChangesAsync(token);
            }

            var itemOrder = 0;
            foreach (var (serviceCode, quantity) in definition.Items)
            {
                if (!servicesByCode.TryGetValue(serviceCode, out var service))
                    continue;
                var exists = await _db.ServicePackageItems.AnyAsync(
                    item => item.SalonId == owner.SalonId &&
                            item.ServicePackageId == package.Id &&
                            item.ServiceId == service.Id &&
                            item.DeletedAtUtc == null,
                    token);
                if (exists)
                    continue;

                _db.ServicePackageItems.Add(new ServicePackageItem
                {
                    SalonId = owner.SalonId,
                    ServicePackageId = package.Id,
                    ServiceId = service.Id,
                    AllowedQuantity = quantity,
                    DisplayOrder = itemOrder++,
                    CreatedByUserId = owner.Id
                });
            }

            foreach (var branch in branches)
            {
                if (!await _db.BranchServicePackages.AnyAsync(
                        item => item.SalonId == owner.SalonId &&
                                item.BranchId == branch.Id &&
                                item.ServicePackageId == package.Id &&
                                item.DeletedAtUtc == null,
                        token))
                {
                    _db.BranchServicePackages.Add(new BranchServicePackage
                    {
                        SalonId = owner.SalonId,
                        BranchId = branch.Id,
                        ServicePackageId = package.Id,
                        AvailableFrom = today.AddMonths(-1),
                        AvailableTo = today.AddYears(1),
                        CreatedByUserId = owner.Id
                    });
                }
            }
        }

        await _db.SaveChangesAsync(token);
        return new BenefitSeedResult(
            membershipPlans.Count,
            subscriptionCount,
            loyaltyCount,
            packages.Count);
    }

    private async Task<int> SeedOffersAsync(
        AppUser owner,
        IReadOnlyList<Branch> branches,
        IReadOnlyList<SalonService> services,
        CancellationToken token)
    {
        var todayUtc = DateTime.UtcNow;
        var definitions = new[]
        {
            new
            {
                Code = "DEMO-WELCOME",
                English = "Welcome Beauty Offer",
                Arabic = "عرض الترحيب بالجمال",
                DiscountType = "PERCENTAGE",
                DiscountValue = 10m,
                MaximumDiscount = (decimal?)8m,
                MinimumSpend = 15m,
                FirstBookingOnly = true
            },
            new
            {
                Code = "DEMO-WEEKDAY",
                English = "Weekday Refresh",
                Arabic = "انتعاش أيام الأسبوع",
                DiscountType = "FIXED",
                DiscountValue = 3m,
                MaximumDiscount = (decimal?)null,
                MinimumSpend = 20m,
                FirstBookingOnly = false
            }
        };

        var created = 0;
        foreach (var definition in definitions)
        {
            var offer = await _db.CustomerOffers
                .Include(item => item.Branches)
                .Include(item => item.Services)
                .SingleOrDefaultAsync(
                    item => item.SalonId == owner.SalonId && item.Code == definition.Code,
                    token);

            if (offer is null)
            {
                offer = new CustomerOffer
                {
                    SalonId = owner.SalonId,
                    Code = definition.Code,
                    NameEnglish = definition.English,
                    NameArabic = definition.Arabic,
                    DescriptionEnglish = "Generated local demo offer.",
                    DescriptionArabic = "عرض تجريبي محلي",
                    DiscountType = definition.DiscountType,
                    DiscountValue = definition.DiscountValue,
                    MaximumDiscount = definition.MaximumDiscount,
                    MinimumSpend = definition.MinimumSpend,
                    StartsAtUtc = todayUtc.AddDays(-30),
                    EndsAtUtc = todayUtc.AddDays(120),
                    FirstBookingOnly = definition.FirstBookingOnly,
                    MaximumUsesPerCustomer = definition.FirstBookingOnly ? 1 : 3,
                    CreatedByUserId = owner.Id
                };
                _db.CustomerOffers.Add(offer);
                await _db.SaveChangesAsync(token);
                created++;
            }

            foreach (var branch in branches)
            {
                if (!offer.Branches.Any(item => item.BranchId == branch.Id))
                {
                    offer.Branches.Add(new CustomerOfferBranch
                    {
                        SalonId = owner.SalonId,
                        BranchId = branch.Id,
                        CreatedByUserId = owner.Id
                    });
                }
            }

            foreach (var service in services.Take(8))
            {
                if (!offer.Services.Any(item => item.ServiceId == service.Id))
                {
                    offer.Services.Add(new CustomerOfferService
                    {
                        SalonId = owner.SalonId,
                        ServiceId = service.Id,
                        CreatedByUserId = owner.Id
                    });
                }
            }
        }

        await _db.SaveChangesAsync(token);
        return created;
    }

    private async Task<int> SeedEmployeeShiftsAsync(
        AppUser owner,
        IReadOnlyList<Branch> branches,
        IReadOnlyList<EmployeeProfile> employees,
        CancellationToken token)
    {
        var employeeIds = employees.Select(item => item.Id).ToArray();
        var primaryAssignments = await _db.EmployeeBranchAssignments
            .AsNoTracking()
            .Where(item =>
                item.SalonId == owner.SalonId &&
                item.IsPrimary &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                employeeIds.Contains(item.EmployeeId))
            .ToDictionaryAsync(item => item.EmployeeId, item => item.BranchId, token);

        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
        var created = 0;
        for (var dayOffset = 0; dayOffset < 14; dayOffset++)
        {
            var date = today.AddDays(dayOffset);
            if ((int)date.DayOfWeek == 5)
                continue;

            for (var employeeIndex = 0; employeeIndex < employees.Count; employeeIndex++)
            {
                var employee = employees[employeeIndex];
                var branchId = primaryAssignments.GetValueOrDefault(
                    employee.Id,
                    branches[employeeIndex % branches.Count].Id);

                var exists = await _db.EmployeeShifts.AnyAsync(
                    item =>
                        item.SalonId == owner.SalonId &&
                        item.EmployeeId == employee.Id &&
                        item.BranchId == branchId &&
                        item.ShiftDate == date &&
                        item.IsActive &&
                        item.DeletedAtUtc == null,
                    token);
                if (exists)
                    continue;

                _db.EmployeeShifts.Add(new EmployeeShift
                {
                    SalonId = owner.SalonId,
                    EmployeeId = employee.Id,
                    BranchId = branchId,
                    ShiftDate = date,
                    StartTime = new TimeOnly(10, 0),
                    EndTime = new TimeOnly(19, 0),
                    BreakMinutes = 60,
                    CreatedByUserId = owner.Id
                });
                created++;
            }
        }

        await _db.SaveChangesAsync(token);
        return created;
    }

    private async Task<PurchaseSeedResult> SeedPurchasesAsync(
        AppUser owner,
        IReadOnlyList<Branch> branches,
        IReadOnlyList<Product> products,
        CancellationToken token)
    {
        if (products.Count == 0)
            return new PurchaseSeedResult(0, 0);

        var supplierDefinitions = new[]
        {
            new { Code = "DEMO-SUP-01", English = "Gulf Beauty Supplies", Arabic = "مستلزمات الخليج للتجميل", Mobile = "96550000001" },
            new { Code = "DEMO-SUP-02", English = "Pearl Salon Trading", Arabic = "تجارة صالون بيرل", Mobile = "96550000002" }
        };
        var suppliers = await _db.Suppliers
            .Where(item => item.SalonId == owner.SalonId && item.Code.StartsWith("DEMO-SUP-"))
            .ToDictionaryAsync(item => item.Code, token);

        foreach (var definition in supplierDefinitions)
        {
            if (suppliers.ContainsKey(definition.Code))
                continue;

            var supplier = new Supplier
            {
                SalonId = owner.SalonId,
                Code = definition.Code,
                NameEnglish = definition.English,
                NameArabic = definition.Arabic,
                ContactPerson = "Demo Contact",
                MobileNormalized = definition.Mobile,
                AddressEnglish = "Kuwait",
                AddressArabic = "الكويت",
                PaymentTermsDays = 30,
                Notes = "Fictional local demo supplier",
                CreatedByUserId = owner.Id
            };
            _db.Suppliers.Add(supplier);
            suppliers.Add(supplier.Code, supplier);
        }
        await _db.SaveChangesAsync(token);

        var createdOrders = 0;
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
        var supplierList = suppliers.Values.OrderBy(item => item.Code).ToArray();
        for (var branchIndex = 0; branchIndex < branches.Count; branchIndex++)
        {
            var branch = branches[branchIndex];
            for (var orderIndex = 0; orderIndex < 2; orderIndex++)
            {
                var number = $"DEMO-PO-{branch.Code}-{orderIndex + 1:000}";
                if (await _db.PurchaseOrders.AnyAsync(
                        item => item.SalonId == owner.SalonId && item.PurchaseOrderNumber == number,
                        token))
                    continue;

                var supplier = supplierList[(branchIndex + orderIndex) % supplierList.Length];
                var status = orderIndex == 0 ? PurchaseOrderStatuses.Approved : PurchaseOrderStatuses.Submitted;
                var localDate = today.AddDays(-(10 + branchIndex * 2 + orderIndex));
                var timestamp = ToKuwaitUtc(localDate, 9, 0);
                var selectedProducts = products
                    .Skip((branchIndex * 2 + orderIndex) % products.Count)
                    .Concat(products)
                    .DistinctBy(item => item.Id)
                    .Take(Math.Min(4, products.Count))
                    .ToArray();

                var order = new PurchaseOrder
                {
                    SalonId = owner.SalonId,
                    BranchId = branch.Id,
                    SupplierId = supplier.Id,
                    PurchaseOrderNumber = number,
                    Status = status,
                    SupplierCodeSnapshot = supplier.Code,
                    SupplierNameEnglishSnapshot = supplier.NameEnglish,
                    SupplierNameArabicSnapshot = supplier.NameArabic,
                    SupplierMobileSnapshot = supplier.MobileNormalized,
                    CurrencyCodeSnapshot = owner.Salon.Settings.CurrencyCode,
                    CurrencyDecimalDigitsSnapshot = owner.Salon.Settings.CurrencyDecimalDigits,
                    TimeZoneIdSnapshot = owner.Salon.Settings.TimeZoneId,
                    LocalOrderDate = localDate,
                    ExpectedDeliveryDate = localDate.AddDays(7),
                    SubmittedAtUtc = timestamp,
                    ApprovedAtUtc = status == PurchaseOrderStatuses.Approved ? timestamp.AddHours(2) : null,
                    Notes = "Demo purchase order",
                    CreatedAtUtc = timestamp,
                    CreatedByUserId = owner.Id
                };

                var displayOrder = 0;
                foreach (var product in selectedProducts)
                {
                    var quantity = 12 + displayOrder * 3;
                    var total = RoundMoney(quantity * product.CostPrice, owner);
                    order.Lines.Add(new PurchaseOrderLine
                    {
                        SalonId = owner.SalonId,
                        ProductId = product.Id,
                        ProductCodeSnapshot = product.Code,
                        ProductNameEnglishSnapshot = product.NameEnglish,
                        ProductNameArabicSnapshot = product.NameArabic,
                        UnitOfMeasureSnapshot = product.UnitOfMeasure,
                        OrderedQuantity = quantity,
                        ReceivedQuantity = 0,
                        UnitCostSnapshot = product.CostPrice,
                        DiscountAmount = 0,
                        TaxAmount = 0,
                        TotalAmount = total,
                        DisplayOrder = displayOrder++,
                        CreatedAtUtc = timestamp,
                        CreatedByUserId = owner.Id
                    });
                    order.SubtotalAmount += total;
                }
                order.TotalAmount = order.SubtotalAmount;

                order.StatusHistory.Add(new PurchaseOrderStatusHistory
                {
                    SalonId = owner.SalonId,
                    FromStatus = PurchaseOrderStatuses.Draft,
                    ToStatus = PurchaseOrderStatuses.Submitted,
                    ChangedAtUtc = timestamp,
                    ChangedByUserId = owner.Id,
                    BranchIdSnapshot = branch.Id
                });
                if (status == PurchaseOrderStatuses.Approved)
                {
                    order.StatusHistory.Add(new PurchaseOrderStatusHistory
                    {
                        SalonId = owner.SalonId,
                        FromStatus = PurchaseOrderStatuses.Submitted,
                        ToStatus = PurchaseOrderStatuses.Approved,
                        ChangedAtUtc = timestamp.AddHours(2),
                        ChangedByUserId = owner.Id,
                        BranchIdSnapshot = branch.Id
                    });
                }

                _db.PurchaseOrders.Add(order);
                createdOrders++;
            }
        }

        await _db.SaveChangesAsync(token);
        return new PurchaseSeedResult(suppliers.Count, createdOrders);
    }

    private async Task<int> SeedOpeningStockAsync(
        AppUser owner,
        IReadOnlyList<Branch> branches,
        IReadOnlyList<Product> products,
        CancellationToken token)
    {
        if (products.Count == 0)
            return 0;

        var created = 0;
        foreach (var branch in branches)
        {
            var idempotencyKey = $"DEMO-OPENING-STOCK-{branch.Id}";
            if (await _db.StockTransactions.AnyAsync(
                    item => item.SalonId == owner.SalonId && item.IdempotencyKey == idempotencyKey,
                    token))
                continue;

            var runtime = await _inventoryRuntime.ResolveBranchAsync(owner.SalonId, branch.Id, token);
            var scope = new InventoryScope(owner.Id, owner.SalonId, branch.Id);
            await _stockLedger.PostAsync(
                scope,
                runtime,
                StockTransactionTypes.OpeningBalance,
                runtime.TodayLocalDate.AddDays(-30),
                StockReferenceTypes.OpeningBalance,
                null,
                $"DEMO-OPENING-{branch.Code}",
                null,
                idempotencyKey,
                null,
                products.Select((product, index) => new StockPostingLine(
                    product.Id,
                    25 + (index % 6) * 5,
                    product.CostPrice,
                    null)).ToArray(),
                token);
            await _db.SaveChangesAsync(token);
            created++;
        }

        return created;
    }

    private async Task<int> SeedAttendanceAsync(
        AppUser owner,
        IReadOnlyList<Branch> branches,
        IReadOnlyList<EmployeeProfile> employees,
        CancellationToken token)
    {
        var employeeIds = employees.Select(employee => employee.Id).ToArray();
        var primaryAssignments = await _db.EmployeeBranchAssignments
            .AsNoTracking()
            .Where(item =>
                item.SalonId == owner.SalonId &&
                item.IsPrimary &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                employeeIds.Contains(item.EmployeeId))
            .ToDictionaryAsync(item => item.EmployeeId, item => item.BranchId, token);

        var created = 0;
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
        for (var dayOffset = 1; dayOffset <= 14; dayOffset++)
        {
            var date = today.AddDays(-dayOffset);
            for (var employeeIndex = 0; employeeIndex < employees.Count; employeeIndex++)
            {
                var employee = employees[employeeIndex];
                var branchId = primaryAssignments.GetValueOrDefault(
                    employee.Id,
                    branches[employeeIndex % branches.Count].Id);
                if (await _db.AttendanceRecords.AnyAsync(
                        item => item.SalonId == owner.SalonId &&
                                item.EmployeeId == employee.Id &&
                                item.BranchId == branchId &&
                                item.LocalAttendanceDate == date,
                        token))
                    continue;

                var absent = (dayOffset + employeeIndex) % 17 == 0;
                var halfDay = !absent && (dayOffset + employeeIndex) % 13 == 0;
                DateTime? checkIn = absent
                    ? null
                    : ToKuwaitUtc(date, 10, employeeIndex % 4 * 3);
                var workedMinutes = absent ? 0 : halfDay ? 240 : 480;
                var breakMinutes = absent || halfDay ? 0 : 60;
                var checkOut = checkIn?.AddMinutes(workedMinutes + breakMinutes);

                _db.AttendanceRecords.Add(new AttendanceRecord
                {
                    SalonId = owner.SalonId,
                    BranchId = branchId,
                    EmployeeId = employee.Id,
                    LocalAttendanceDate = date,
                    Status = absent
                        ? AttendanceStatuses.Absent
                        : halfDay
                            ? AttendanceStatuses.HalfDay
                            : AttendanceStatuses.Present,
                    CheckInAtUtc = checkIn,
                    CheckOutAtUtc = checkOut,
                    ScheduledMinutes = 540,
                    WorkedMinutes = workedMinutes,
                    BreakMinutes = breakMinutes,
                    LateMinutes = absent ? 0 : employeeIndex % 3 * 5,
                    OvertimeMinutes = !absent && employeeIndex % 4 == 0 ? 20 : 0,
                    Source = AttendanceSources.Import,
                    Notes = "Generated demo attendance",
                    CreatedAtUtc = checkIn ?? ToKuwaitUtc(date, 19, 0),
                    CreatedByUserId = owner.Id
                });
                created++;
            }
        }

        await _db.SaveChangesAsync(token);
        return created;
    }

    private async Task<CommissionRule> EnsureCommissionRuleAsync(
        AppUser owner,
        CancellationToken token)
    {
        var existing = await _db.CommissionRules.SingleOrDefaultAsync(
            item => item.SalonId == owner.SalonId &&
                    item.Code == "DEMO-SERVICE-10" &&
                    item.DeletedAtUtc == null,
            token);
        if (existing is not null)
            return existing;

        var rule = new CommissionRule
        {
            SalonId = owner.SalonId,
            Code = "DEMO-SERVICE-10",
            Name = "Demo service commission 10%",
            AppliesTo = CommissionAppliesTo.Service,
            CalculationMethod = CommissionCalculationMethods.Percentage,
            Basis = CommissionBases.NetBeforeTax,
            Value = 10m,
            EffectiveFrom = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-1)),
            Priority = 100,
            CreatedByUserId = owner.Id
        };
        _db.CommissionRules.Add(rule);
        await _db.SaveChangesAsync(token);
        return rule;
    }

    private async Task<SalesSeedResult> SeedSalesAsync(
        AppUser owner,
        IReadOnlyList<Branch> branches,
        IReadOnlyList<Customer> customers,
        IReadOnlyList<EmployeeProfile> employees,
        IReadOnlyList<SalonService> services,
        IReadOnlyList<Product> products,
        IReadOnlyList<SalonPaymentMethod> paymentMethods,
        CommissionRule commissionRule,
        CancellationToken token)
    {
        var demoSkills = await _db.EmployeeSkills
            .AsNoTracking()
            .Include(item => item.Employee)
            .Include(item => item.Service)
            .Where(item =>
                item.SalonId == owner.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.Employee.Code.StartsWith("DEMO-E"))
            .OrderBy(item => item.Employee.Code)
            .ThenBy(item => item.Service.Code)
            .ToListAsync(token);
        if (demoSkills.Count == 0)
            throw new InvalidOperationException("Demo employee skills are required before sales seeding.");

        var methods = paymentMethods
            .Where(item => item.PaymentMethod is not null)
            .OrderBy(item => item.DisplayOrder)
            .ToArray();
        var existingNumbers = (await _db.SalonInvoices
                .AsNoTracking()
                .Where(item => item.SalonId == owner.SalonId && item.InvoiceNumber!.StartsWith("DEMO-INV-"))
                .Select(item => item.InvoiceNumber!)
                .ToListAsync(token))
            .ToHashSet(StringComparer.Ordinal);

        var invoiceCount = 0;
        var paymentCount = 0;
        var commissionCount = 0;
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));

        for (var dayOffset = 0; dayOffset < 30; dayOffset++)
        {
            var date = today.AddDays(-dayOffset);
            for (var slot = 0; slot < 3; slot++)
            {
                var invoiceNumber = $"DEMO-INV-{date:yyyyMMdd}-{slot + 1:00}";
                if (existingNumbers.Contains(invoiceNumber))
                    continue;

                var branch = branches[(dayOffset + slot) % branches.Count];
                var customer = customers[(dayOffset * 3 + slot) % customers.Count];
                var skill = demoSkills[(dayOffset * 3 + slot) % demoSkills.Count];
                var employee = employees.FirstOrDefault(item => item.Id == skill.EmployeeId) ?? skill.Employee;
                var service = services.FirstOrDefault(item => item.Id == skill.ServiceId) ?? skill.Service;
                var timestamp = ToKuwaitUtc(date, 11 + slot * 2, (dayOffset * 7) % 45);
                var serviceGross = RoundMoney(service.Price, owner);
                var discount = (dayOffset + slot) % 5 == 0
                    ? RoundMoney(Math.Min(2m, serviceGross * 0.10m), owner)
                    : 0m;
                var serviceTotal = serviceGross - discount;
                var includeProduct = products.Count > 0 && (dayOffset + slot) % 4 == 0;
                var product = includeProduct
                    ? products[(dayOffset + slot) % products.Count]
                    : null;
                var productTotal = product is null ? 0m : RoundMoney(product.RetailPrice, owner);
                var grandTotal = serviceTotal + productTotal;

                var invoice = new SalonInvoice
                {
                    SalonId = owner.SalonId,
                    BranchId = branch.Id,
                    PosNo = branch.PosNo,
                    CustomerId = customer.Id,
                    InvoiceNumber = null,
                    Source = "POS",
                    CountryCodeSnapshot = owner.Salon.Settings.CountryCode,
                    CurrencyCodeSnapshot = owner.Salon.Settings.CurrencyCode,
                    CurrencyDecimalDigitsSnapshot = owner.Salon.Settings.CurrencyDecimalDigits,
                    TimeZoneIdSnapshot = owner.Salon.Settings.TimeZoneId,
                    CashierNameSnapshot = owner.FullName,
                    SalonNameSnapshot = owner.Salon.Name,
                    BranchCodeSnapshot = branch.Code,
                    BranchNameSnapshot = branch.Name,
                    BranchPhoneSnapshot = branch.Phone,
                    BranchEmailSnapshot = branch.Email,
                    BranchAddressLine1Snapshot = branch.AddressLine1,
                    BranchAddressLine2Snapshot = branch.AddressLine2,
                    BranchLocalitySnapshot = branch.Locality,
                    BranchAdministrativeAreaSnapshot = branch.AdministrativeArea,
                    BranchPostalCodeSnapshot = branch.PostalCode,
                    CustomerCodeSnapshot = customer.Code,
                    CustomerNameSnapshot = customer.FullName,
                    CustomerMobileSnapshot = customer.MobileNormalized,
                    LocalBusinessDate = date,
                    Status = InvoiceStatuses.Draft,
                    SettlementStatus = InvoiceSettlementStatuses.Unpaid,
                    GrossAmount = serviceGross + productTotal,
                    LineAdjustmentAmount = discount,
                    InvoiceAdjustmentAmount = 0,
                    TaxableAmount = grandTotal,
                    TaxAmount = 0,
                    RoundingAmount = 0,
                    GrandTotalAmount = grandTotal,
                    PaidAmount = 0,
                    RefundedAmount = 0,
                    BalanceDueAmount = grandTotal,
                    Notes = "Generated demo sale",
                    PostedAtUtc = null,
                    CreatedAtUtc = timestamp,
                    CreatedByUserId = owner.Id
                };

                var serviceLine = new InvoiceLine
                {
                    SalonId = owner.SalonId,
                    LineType = InvoiceLineTypes.Service,
                    ServiceId = service.Id,
                    ItemCodeSnapshot = service.Code,
                    ItemNameEnglishSnapshot = service.NameEnglish,
                    ItemNameArabicSnapshot = service.NameArabic,
                    UnitOfMeasureSnapshot = "SERVICE",
                    Quantity = 1,
                    CatalogUnitPriceSnapshot = service.Price,
                    ChargedUnitPriceSnapshot = service.Price,
                    GrossAmount = serviceGross,
                    LineAdjustmentAmount = discount,
                    AllocatedInvoiceAdjustmentAmount = 0,
                    DiscountedAmount = serviceTotal,
                    TaxableBaseAmount = serviceTotal,
                    TaxAmount = 0,
                    LineTotalAmount = serviceTotal,
                    PricesIncludeTaxSnapshot = false,
                    DisplayOrder = 0,
                    CreatedAtUtc = timestamp,
                    CreatedByUserId = owner.Id
                };
                invoice.Lines.Add(serviceLine);

                InvoiceLine? productLine = null;
                if (product is not null)
                {
                    productLine = new InvoiceLine
                    {
                        SalonId = owner.SalonId,
                        LineType = InvoiceLineTypes.Product,
                        ProductId = product.Id,
                        ItemCodeSnapshot = product.Code,
                        ItemNameEnglishSnapshot = product.NameEnglish,
                        ItemNameArabicSnapshot = product.NameArabic,
                        UnitOfMeasureSnapshot = product.UnitOfMeasure,
                        Quantity = 1,
                        CatalogUnitPriceSnapshot = product.RetailPrice,
                        ChargedUnitPriceSnapshot = product.RetailPrice,
                        ProductUnitCostSnapshot = product.CostPrice,
                        ProductTotalCostSnapshot = product.CostPrice,
                        GrossAmount = productTotal,
                        LineAdjustmentAmount = 0,
                        AllocatedInvoiceAdjustmentAmount = 0,
                        DiscountedAmount = productTotal,
                        TaxableBaseAmount = productTotal,
                        TaxAmount = 0,
                        LineTotalAmount = productTotal,
                        PricesIncludeTaxSnapshot = false,
                        DisplayOrder = 1,
                        CreatedAtUtc = timestamp,
                        CreatedByUserId = owner.Id
                    };
                    invoice.Lines.Add(productLine);
                }

                _db.SalonInvoices.Add(invoice);
                await _db.SaveChangesAsync(token);

                invoice.InvoiceNumber = invoiceNumber;
                invoice.Status = InvoiceStatuses.Posted;
                invoice.SettlementStatus = InvoiceSettlementStatuses.Paid;
                invoice.PaidAmount = grandTotal;
                invoice.BalanceDueAmount = 0;
                invoice.PostedAtUtc = timestamp;

                var lineEmployee = new InvoiceLineEmployee
                {
                    SalonId = owner.SalonId,
                    InvoiceId = invoice.Id,
                    InvoiceLineId = serviceLine.Id,
                    EmployeeId = employee.Id,
                    EmployeeCodeSnapshot = employee.Code,
                    EmployeeNameSnapshot = employee.NameEnglish,
                    EmployeeNameArabicSnapshot = employee.NameArabic,
                    IsPrimary = true,
                    ContributionMethod = "PERCENTAGE",
                    ContributionValue = 100m,
                    CreatedAtUtc = timestamp,
                    CreatedByUserId = owner.Id
                };
                _db.InvoiceLineEmployees.Add(lineEmployee);

                if (discount > 0)
                {
                    _db.InvoiceAdjustments.Add(new InvoiceAdjustment
                    {
                        SalonId = owner.SalonId,
                        InvoiceId = invoice.Id,
                        InvoiceLineId = serviceLine.Id,
                        Scope = InvoiceAdjustmentScopes.Line,
                        AdjustmentType = InvoiceAdjustmentTypes.ManualDiscount,
                        CalculationMethod = InvoiceAdjustmentCalculationMethods.Amount,
                        RequestedValue = discount,
                        CalculatedAmount = discount,
                        Reason = "Demo promotion",
                        DisplayOrder = 0,
                        CreatedAtUtc = timestamp,
                        CreatedByUserId = owner.Id
                    });
                }

                invoice.StatusHistory.Add(new InvoiceStatusHistory
                {
                    SalonId = owner.SalonId,
                    BranchId = branch.Id,
                    InvoiceId = invoice.Id,
                    EventType = InvoiceStatusEventTypes.Commercial,
                    FromCommercialStatus = InvoiceStatuses.Draft,
                    ToCommercialStatus = InvoiceStatuses.Posted,
                    ChangedAtUtc = timestamp,
                    ChangedByUserId = owner.Id
                });
                invoice.StatusHistory.Add(new InvoiceStatusHistory
                {
                    SalonId = owner.SalonId,
                    BranchId = branch.Id,
                    InvoiceId = invoice.Id,
                    EventType = InvoiceStatusEventTypes.Settlement,
                    FromSettlementStatus = InvoiceSettlementStatuses.Unpaid,
                    ToSettlementStatus = InvoiceSettlementStatuses.Paid,
                    ChangedAtUtc = timestamp.AddMinutes(1),
                    ChangedByUserId = owner.Id
                });

                var split = methods.Length > 1 && (dayOffset + slot) % 7 == 0 && grandTotal >= 2m;
                var paymentParts = split
                    ? new[] { RoundMoney(grandTotal / 2m, owner), grandTotal - RoundMoney(grandTotal / 2m, owner) }
                    : new[] { grandTotal };

                for (var paymentIndex = 0; paymentIndex < paymentParts.Length; paymentIndex++)
                {
                    var method = methods[(dayOffset + slot + paymentIndex) % methods.Length];
                    var amount = paymentParts[paymentIndex];
                    var isCash = method.PaymentMethod.Code == PosPaymentMethodCodes.Cash;
                    var payment = new InvoicePayment
                    {
                        SalonId = owner.SalonId,
                        BranchId = branch.Id,
                        InvoiceId = invoice.Id,
                        PaymentNumber = $"DEMO-PAY-{date:yyyyMMdd}-{slot + 1:00}-{paymentIndex + 1}",
                        SalonPaymentMethodId = method.Id,
                        PaymentMethodId = method.PaymentMethodId,
                        MethodCodeSnapshot = method.PaymentMethod.Code,
                        MethodNameSnapshot = method.DisplayName,
                        ProviderCodeSnapshot = method.ProviderCode,
                        Direction = InvoicePaymentDirections.Payment,
                        Status = InvoicePaymentStatuses.Succeeded,
                        Amount = amount,
                        CashTenderedAmount = isCash ? amount : null,
                        CashChangeReturnedAmount = isCash ? 0m : null,
                        CurrencyCodeSnapshot = owner.Salon.Settings.CurrencyCode,
                        CurrencyDecimalDigitsSnapshot = owner.Salon.Settings.CurrencyDecimalDigits,
                        ExternalReference = isCash
                            ? null
                            : $"DEMO-REF-{date:yyyyMMdd}-{slot + 1:00}-{paymentIndex + 1}",
                        IdempotencyKey = $"DEMO-PAY-KEY-{date:yyyyMMdd}-{slot + 1:00}-{paymentIndex + 1}",
                        RequestHash = $"demo-{date:yyyyMMdd}-{slot + 1:00}-{paymentIndex + 1}",
                        InitiatedAtUtc = timestamp,
                        SucceededAtUtc = timestamp.AddMinutes(1),
                        CreatedAtUtc = timestamp,
                        CreatedByUserId = owner.Id
                    };
                    payment.StatusHistory.Add(new InvoicePaymentStatusHistory
                    {
                        SalonId = owner.SalonId,
                        BranchId = branch.Id,
                        InvoiceId = invoice.Id,
                        FromStatus = InvoicePaymentStatuses.Pending,
                        ToStatus = InvoicePaymentStatuses.Succeeded,
                        ChangedAtUtc = timestamp.AddMinutes(1),
                        ChangedByUserId = owner.Id
                    });
                    _db.InvoicePayments.Add(payment);
                    paymentCount++;
                }

                await _db.SaveChangesAsync(token);

                if (!await _db.EmployeeCommissions.AnyAsync(
                        item => item.SalonId == owner.SalonId &&
                                item.InvoiceLineEmployeeId == lineEmployee.Id &&
                                item.ReversesCommissionId == null,
                        token))
                {
                    var commissionAmount = RoundMoney(serviceTotal * commissionRule.Value / 100m, owner);
                    if (commissionAmount > 0)
                    {
                        _db.EmployeeCommissions.Add(new EmployeeCommission
                        {
                            SalonId = owner.SalonId,
                            BranchId = branch.Id,
                            EmployeeId = employee.Id,
                            InvoiceId = invoice.Id,
                            InvoiceLineId = serviceLine.Id,
                            InvoiceLineEmployeeId = lineEmployee.Id,
                            CommissionRuleId = commissionRule.Id,
                            LocalBusinessDate = date,
                            Status = EmployeeCommissionStatuses.Earned,
                            CalculationMethodSnapshot = commissionRule.CalculationMethod,
                            BasisSnapshot = commissionRule.Basis,
                            BasisAmount = serviceTotal,
                            RuleValue = commissionRule.Value,
                            ContributionPercentage = 100m,
                            CommissionAmount = commissionAmount,
                            EarnedAtUtc = timestamp,
                            Reason = "Generated demo commission",
                            CreatedAtUtc = timestamp,
                            CreatedByUserId = owner.Id
                        });
                        commissionCount++;
                    }
                }

                if (productLine is not null && product is not null)
                {
                    var runtime = await _inventoryRuntime.ResolveBranchAsync(owner.SalonId, branch.Id, token);
                    var scope = new InventoryScope(owner.Id, owner.SalonId, branch.Id);
                    await _stockLedger.PostAsync(
                        scope,
                        runtime,
                        StockTransactionTypes.PosSale,
                        date,
                        StockReferenceTypes.Invoice,
                        invoice.Id,
                        invoice.InvoiceNumber,
                        null,
                        $"DEMO-STOCK-SALE-{invoice.Id}",
                        null,
                        [new StockPostingLine(product.Id, -1m, product.CostPrice, productLine.Id)],
                        token);
                }

                await _db.SaveChangesAsync(token);
                existingNumbers.Add(invoiceNumber);
                invoiceCount++;
            }
        }

        return new SalesSeedResult(invoiceCount, paymentCount, commissionCount);
    }

    private async Task<int> SeedCashRegisterHistoryAsync(
        AppUser owner,
        CancellationToken token)
    {
        var cashRows = await (
            from payment in _db.InvoicePayments.AsNoTracking()
            join invoice in _db.SalonInvoices.AsNoTracking()
                on payment.InvoiceId equals invoice.Id
            where payment.SalonId == owner.SalonId &&
                  payment.MethodCodeSnapshot == PosPaymentMethodCodes.Cash &&
                  payment.Status == InvoicePaymentStatuses.Succeeded &&
                  payment.Direction == InvoicePaymentDirections.Payment &&
                  invoice.InvoiceNumber != null &&
                  invoice.InvoiceNumber.StartsWith("DEMO-INV-")
            group payment by new
            {
                invoice.BranchId,
                invoice.LocalBusinessDate
            }
            into groupRow
            select new
            {
                groupRow.Key.BranchId,
                groupRow.Key.LocalBusinessDate,
                CashReceived = groupRow.Sum(item => item.Amount),
                CashChange = groupRow.Sum(item => item.CashChangeReturnedAmount ?? 0m)
            })
            .ToListAsync(token);

        var created = 0;
        foreach (var row in cashRows)
        {
            var exists = await _db.CashRegisterSessions.AnyAsync(
                item =>
                    item.SalonId == owner.SalonId &&
                    item.BranchId == row.BranchId &&
                    item.CashierUserId == owner.Id &&
                    item.BusinessDate == row.LocalBusinessDate,
                token);
            if (exists)
                continue;

            var openingFloat = 20m;
            var expected = openingFloat + row.CashReceived - row.CashChange;
            _db.CashRegisterSessions.Add(new CashRegisterSession
            {
                SalonId = owner.SalonId,
                BranchId = row.BranchId,
                CashierUserId = owner.Id,
                BusinessDate = row.LocalBusinessDate,
                OpenedAtUtc = ToKuwaitUtc(row.LocalBusinessDate, 9, 30),
                OpeningFloatAmount = openingFloat,
                Status = CashRegisterStatuses.Closed,
                ClosedAtUtc = ToKuwaitUtc(row.LocalBusinessDate, 20, 0),
                CashReceivedAmount = row.CashReceived,
                CashChangeAmount = row.CashChange,
                CashRefundAmount = 0,
                ExpectedCashAmount = expected,
                DeclaredCashAmount = expected,
                VarianceAmount = 0,
                ApprovalStatus = CashRegisterApprovalStatuses.NotRequired,
                CreatedByUserId = owner.Id
            });
            created++;
        }

        await _db.SaveChangesAsync(token);
        return created;
    }

    private async Task<int> SeedPayrollAsync(
        AppUser owner,
        IReadOnlyList<EmployeeProfile> employees,
        CancellationToken token)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
        var firstOfCurrent = new DateOnly(today.Year, today.Month, 1);
        var end = firstOfCurrent.AddDays(-1);
        var start = new DateOnly(end.Year, end.Month, 1);
        var periodNumber = $"DEMO-PAYROLL-{start:yyyyMM}";

        if (await _db.PayrollPeriods.AnyAsync(
                item => item.SalonId == owner.SalonId && item.PeriodNumber == periodNumber,
                token))
            return 0;

        var commissions = await _db.EmployeeCommissions
            .AsNoTracking()
            .Where(item =>
                item.SalonId == owner.SalonId &&
                item.Status == EmployeeCommissionStatuses.Earned &&
                item.LocalBusinessDate >= start &&
                item.LocalBusinessDate <= end)
            .GroupBy(item => item.EmployeeId)
            .Select(group => new { EmployeeId = group.Key, Amount = group.Sum(item => item.CommissionAmount) })
            .ToDictionaryAsync(item => item.EmployeeId, item => item.Amount, token);

        var period = new PayrollPeriod
        {
            SalonId = owner.SalonId,
            PeriodNumber = periodNumber,
            StartDate = start,
            EndDate = end,
            Status = PayrollStatuses.Paid,
            CurrencyCodeSnapshot = owner.Salon.Settings.CurrencyCode,
            CurrencyDecimalDigitsSnapshot = owner.Salon.Settings.CurrencyDecimalDigits,
            ApprovedAtUtc = DateTime.UtcNow.AddDays(-3),
            ApprovedByUserId = owner.Id,
            PaidAtUtc = DateTime.UtcNow.AddDays(-2),
            PaidByUserId = owner.Id,
            PaymentReference = $"DEMO-PAYROLL-{start:yyyyMM}",
            Notes = "Generated demo payroll",
            CreatedByUserId = owner.Id
        };

        foreach (var employee in employees)
        {
            var baseSalary = 450m + (employee.Id % 4) * 25m;
            var commission = commissions.GetValueOrDefault(employee.Id);
            var gross = baseSalary + commission;
            period.Entries.Add(new PayrollEntry
            {
                SalonId = owner.SalonId,
                EmployeeId = employee.Id,
                EmployeeCodeSnapshot = employee.Code,
                EmployeeNameSnapshot = employee.NameEnglish,
                BaseSalaryAmount = baseSalary,
                AttendanceDeductionAmount = 0,
                CommissionAmount = commission,
                AdjustmentAmount = 0,
                GrossAmount = gross,
                NetAmount = gross,
                ScheduledMinutes = 22 * 480,
                WorkedMinutes = 20 * 480,
                AbsentDays = 1,
                Status = PayrollStatuses.Paid,
                Notes = "Generated demo payroll entry",
                CreatedByUserId = owner.Id
            });
            period.GrossAmount += gross;
            period.CommissionAmount += commission;
            period.NetAmount += gross;
        }

        _db.PayrollPeriods.Add(period);
        await _db.SaveChangesAsync(token);
        return 1;
    }

    private async Task VerifyCompleteSeedAsync(
        long salonId,
        int branchCount,
        CancellationToken token)
    {
        var counts = new
        {
            Branches = await _db.Branches.CountAsync(
                item => item.SalonId == salonId && item.IsActive && item.DeletedAtUtc == null,
                token),
            Services = await _db.Services.CountAsync(
                item => item.SalonId == salonId && item.IsActive && item.DeletedAtUtc == null,
                token),
            Customers = await _db.Customers.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-C"),
                token),
            Employees = await _db.Employees.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-E"),
                token),
            Products = await _db.Products.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-"),
                token),
            Appointments = await _db.Appointments.CountAsync(
                item => item.SalonId == salonId && item.AppointmentNumber.StartsWith("DEMO-A"),
                token),
            Offers = await _db.CustomerOffers.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-"),
                token),
            MembershipPlans = await _db.MembershipPlans.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-"),
                token),
            MembershipSubscriptions = await _db.MembershipSubscriptions.CountAsync(
                item => item.SalonId == salonId,
                token),
            LoyaltyAccounts = await _db.LoyaltyAccounts.CountAsync(
                item => item.SalonId == salonId,
                token),
            Packages = await _db.ServicePackages.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-"),
                token),
            Suppliers = await _db.Suppliers.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-SUP-"),
                token),
            PurchaseOrders = await _db.PurchaseOrders.CountAsync(
                item => item.SalonId == salonId && item.PurchaseOrderNumber.StartsWith("DEMO-PO-"),
                token),
            StockTransactions = await _db.StockTransactions.CountAsync(
                item => item.SalonId == salonId &&
                        item.IdempotencyKey != null &&
                        item.IdempotencyKey.StartsWith("DEMO-"),
                token),
            Shifts = await _db.EmployeeShifts.CountAsync(
                item => item.SalonId == salonId &&
                        item.Employee.Code.StartsWith("DEMO-E") &&
                        item.IsActive &&
                        item.DeletedAtUtc == null,
                token),
            Attendance = await _db.AttendanceRecords.CountAsync(
                item => item.SalonId == salonId && item.Notes == "Generated demo attendance",
                token),
            Invoices = await _db.SalonInvoices.CountAsync(
                item => item.SalonId == salonId &&
                        item.InvoiceNumber != null &&
                        item.InvoiceNumber.StartsWith("DEMO-INV-"),
                token),
            Payments = await _db.InvoicePayments.CountAsync(
                item => item.SalonId == salonId &&
                        item.PaymentNumber.StartsWith("DEMO-PAY-"),
                token),
            Commissions = await _db.EmployeeCommissions.CountAsync(
                item => item.SalonId == salonId && item.Reason == "Generated demo commission",
                token),
            CashRegisters = await _db.CashRegisterSessions.CountAsync(
                item => item.SalonId == salonId &&
                        item.Status == CashRegisterStatuses.Closed,
                token),
            Payroll = await _db.PayrollPeriods.CountAsync(
                item => item.SalonId == salonId && item.PeriodNumber.StartsWith("DEMO-PAYROLL-"),
                token)
        };

        var errors = new List<string>();
        if (counts.Branches < Math.Max(2, branchCount)) errors.Add($"branches={counts.Branches}");
        if (counts.Services < 21) errors.Add($"services={counts.Services}");
        if (counts.Customers < 60) errors.Add($"customers={counts.Customers}");
        if (counts.Employees < 8) errors.Add($"employees={counts.Employees}");
        if (counts.Products < 12) errors.Add($"products={counts.Products}");
        if (counts.Appointments < 42) errors.Add($"appointments={counts.Appointments}");
        if (counts.Offers < 2) errors.Add($"offers={counts.Offers}");
        if (counts.MembershipPlans < 2) errors.Add($"membershipPlans={counts.MembershipPlans}");
        if (counts.MembershipSubscriptions < 12) errors.Add($"membershipSubscriptions={counts.MembershipSubscriptions}");
        if (counts.LoyaltyAccounts < 30) errors.Add($"loyaltyAccounts={counts.LoyaltyAccounts}");
        if (counts.Packages < 2) errors.Add($"packages={counts.Packages}");
        if (counts.Suppliers < 2) errors.Add($"suppliers={counts.Suppliers}");
        if (counts.PurchaseOrders < branchCount * 2) errors.Add($"purchaseOrders={counts.PurchaseOrders}");
        if (counts.StockTransactions < branchCount) errors.Add($"stockTransactions={counts.StockTransactions}");
        if (counts.Shifts < 40) errors.Add($"shifts={counts.Shifts}");
        if (counts.Attendance < 40) errors.Add($"attendance={counts.Attendance}");
        if (counts.Invoices < 90) errors.Add($"invoices={counts.Invoices}");
        if (counts.Payments < 90) errors.Add($"payments={counts.Payments}");
        if (counts.Commissions < 70) errors.Add($"commissions={counts.Commissions}");
        if (counts.CashRegisters < 1) errors.Add($"cashRegisters={counts.CashRegisters}");
        if (counts.Payroll < 1) errors.Add($"payroll={counts.Payroll}");

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                $"Complete Kuwait demo seed verification failed: {string.Join(", ", errors)}.");
        }
    }

    private static DateTime ToKuwaitUtc(DateOnly date, int hour, int minute) =>
        DateTime.SpecifyKind(date.ToDateTime(new TimeOnly(hour, minute)).AddHours(-3), DateTimeKind.Utc);

    private static decimal RoundMoney(decimal value, AppUser owner) =>
        decimal.Round(
            value,
            owner.Salon.Settings.CurrencyDecimalDigits,
            MidpointRounding.AwayFromZero);

    private sealed record BenefitSeedResult(
        int MembershipPlans,
        int MembershipSubscriptions,
        int LoyaltyAccounts,
        int ServicePackages);

    private sealed record PurchaseSeedResult(int Suppliers, int PurchaseOrders);

    private sealed record SalesSeedResult(int Invoices, int Payments, int Commissions);
}

public sealed record KuwaitOperationalDemoSeedResult(
    int MembershipPlans,
    int MembershipSubscriptions,
    int LoyaltyAccounts,
    int ServicePackages,
    int CustomerOffers,
    int EmployeeShifts,
    int Suppliers,
    int PurchaseOrders,
    int OpeningStockTransactions,
    int AttendanceRecords,
    int Invoices,
    int Payments,
    int Commissions,
    int CashRegisterSessions,
    int PayrollPeriods);

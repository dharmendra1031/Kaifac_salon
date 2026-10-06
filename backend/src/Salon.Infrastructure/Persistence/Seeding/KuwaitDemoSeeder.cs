using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Seeding;

// Development-only, repeatable demo data. No real customer contacts or credentials.
public sealed class KuwaitDemoSeeder(SalonDbContext db)
{
    public Task<string> SeedAsync(CancellationToken token = default) =>
        SeedCoreAsync(allowPrimaryLocalDatabase: false, token);

    public Task<string> SeedLocalDevelopmentAsync(CancellationToken token = default) =>
        SeedCoreAsync(allowPrimaryLocalDatabase: true, token);

    private async Task<string> SeedCoreAsync(
        bool allowPrimaryLocalDatabase,
        CancellationToken token)
    {
        var connection = db.Database.GetDbConnection();
        var isLocalDb = connection.DataSource.Contains("(localdb)", StringComparison.OrdinalIgnoreCase);
        var isAuditDatabase = connection.Database.StartsWith(
            "KaifacSalon_Audit_",
            StringComparison.OrdinalIgnoreCase);
        var isPrimaryLocalDatabase =
            allowPrimaryLocalDatabase &&
            connection.Database.Equals("KaifacSalon", StringComparison.OrdinalIgnoreCase);

        if (!isLocalDb || (!isAuditDatabase && !isPrimaryLocalDatabase))
        {
            throw new InvalidOperationException(
                allowPrimaryLocalDatabase
                    ? "Kuwait demo data may only be seeded into LocalDB database 'KaifacSalon' or an isolated KaifacSalon_Audit_* database."
                    : "Kuwait demo data may only be seeded into an isolated LocalDB audit database.");
        }

        var owner = await db.AppUsers.Include(x => x.Salon).ThenInclude(x => x.Settings)
            .Where(x => x.UserType == "OWNER" && x.IsActive && x.DeletedAtUtc == null)
            .OrderBy(x => x.Id).FirstAsync(token);
        if (owner.Salon.Settings.CountryCode != "KW")
            throw new InvalidOperationException("Kuwait demo data requires a Kuwait salon.");

        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(token);
            var branches = await db.Branches.Where(x => x.SalonId == owner.SalonId && x.DeletedAtUtc == null)
                .OrderBy(x => x.Id).ToListAsync(token);
            if (branches.Count == 0) throw new InvalidOperationException("A branch is required.");
            var primary = branches[0];
            primary.Name = "Salmiya Marina";
            primary.Locality = "Salmiya";
            primary.AdministrativeArea = "Hawalli";
            primary.AddressLine1 = "Salem Al Mubarak Street";
            primary.CountryCode = "KW";
            primary.TimeZoneId = "Asia/Kuwait";
            var smokeBranch = branches.FirstOrDefault(x => x.Code == "SMOKE2");
            if (smokeBranch is not null)
            {
                smokeBranch.Name = "Farwaniya Studio";
                smokeBranch.Locality = "Farwaniya";
                smokeBranch.AdministrativeArea = "Farwaniya";
                smokeBranch.AddressLine1 = "Airport Road";
                smokeBranch.CountryCode = "KW";
                smokeBranch.TimeZoneId = "Asia/Kuwait";
            }
            if (branches.Count == 1)
            {
                var second = new Branch
                {
                    SalonId = owner.SalonId, Code = "JABRIYA", Name = "Jabriya Studio",
                    CountryCode = "KW", TimeZoneId = "Asia/Kuwait", Locality = "Jabriya",
                    AdministrativeArea = "Hawalli", AddressLine1 = "Street 1, Block 3",
                    CreatedByUserId = owner.Id
                };
                db.Branches.Add(second);
                await db.SaveChangesAsync(token);
                db.BranchSettings.Add(new BranchSettings { BranchId = second.Id, CreatedByUserId = owner.Id });
                db.UserBranchAccess.Add(new UserBranchAccess
                {
                    UserId = owner.Id, BranchId = second.Id, IsActive = true
                });
                branches.Add(second);
            }

            var branchSequenceDefinitions = new (string DocumentType, string Prefix)[]
            {
                ("CUSTOMER", "CUS"),
                ("EMPLOYEE", "EMP"),
                ("APPOINTMENT", "APT"),
                ("INVOICE", "INV"),
                ("PURCHASE_ORDER", "PO")
            };
            foreach (var branch in branches)
            {
                var ownerAccess = await db.UserBranchAccess.SingleOrDefaultAsync(
                    item => item.UserId == owner.Id && item.BranchId == branch.Id,
                    token);
                if (ownerAccess is null)
                {
                    db.UserBranchAccess.Add(new UserBranchAccess
                    {
                        UserId = owner.Id,
                        BranchId = branch.Id,
                        IsDefault = branch.Id == branches[0].Id,
                        IsActive = true
                    });
                }
                else
                {
                    ownerAccess.IsActive = true;
                }

                foreach (var (documentType, prefix) in branchSequenceDefinitions)
                {
                    if (!await db.DocumentSequences.AnyAsync(
                            item =>
                                item.SalonId == owner.SalonId &&
                                item.BranchId == branch.Id &&
                                item.ScopeType == "BRANCH" &&
                                item.ScopeId == branch.Id &&
                                item.DocumentType == documentType,
                            token))
                    {
                        db.DocumentSequences.Add(new DocumentSequence
                        {
                            SalonId = owner.SalonId,
                            BranchId = branch.Id,
                            ScopeType = "BRANCH",
                            ScopeId = branch.Id,
                            DocumentType = documentType,
                            Prefix = prefix,
                            CurrentValue = 0,
                            ResetPolicy = "NEVER",
                            CreatedByUserId = owner.Id
                        });
                    }
                }
            }
            await db.SaveChangesAsync(token);

            var demoModules = new HashSet<string>(StringComparer.Ordinal)
            {
                "PRODUCTS", "INVENTORY", "PURCHASE", "MULTI_BRANCH", "REPORTS",
                "ATTENDANCE", "COMMISSION", "PAYROLL", "LOYALTY", "MEMBERSHIP", "PACKAGES"
            };
            var moduleSettings = await db.SalonModuleSettings
                .Include(x => x.Module)
                .Where(x => x.SalonId == owner.SalonId)
                .ToListAsync(token);
            foreach (var setting in moduleSettings.Where(x => demoModules.Contains(x.Module.Code)))
                setting.IsEnabled = true;

            var categoryData = new (string Code, string English, string Arabic)[]
            {
                ("HAIR", "Hair Styling", "تصفيف الشعر"), ("COLOR", "Hair Color", "صبغ الشعر"),
                ("NAILS", "Nails", "الأظافر"), ("FACIAL", "Facials", "العناية بالبشرة"),
                ("MAKEUP", "Makeup", "المكياج"), ("BODY", "Body Care", "العناية بالجسم"),
                ("BRIDAL", "Bridal", "العروس"), ("RETAIL", "Retail Consultation", "استشارة المنتجات")
            };
            var categories = await db.ServiceCategories.Where(x => x.SalonId == owner.SalonId)
                .ToDictionaryAsync(x => x.Code, token);
            for (var i = 0; i < categoryData.Length; i++)
            {
                var item = categoryData[i];
                if (categories.ContainsKey(item.Code)) continue;
                var category = new ServiceCategory
                {
                    SalonId = owner.SalonId, Code = item.Code, NameEnglish = item.English,
                    NameArabic = item.Arabic, DisplayOrder = i + 1, CreatedByUserId = owner.Id
                };
                db.ServiceCategories.Add(category);
                categories.Add(item.Code, category);
            }
            await db.SaveChangesAsync(token);

            var serviceData = new (string Category, string Code, string English, string Arabic, int Minutes, decimal Price)[]
            {
                ("HAIR", "CUT", "Signature Haircut", "قص شعر مميز", 45, 12m),
                ("HAIR", "BLOW", "Blow Dry", "استشوار", 35, 8m),
                ("HAIR", "UPDO", "Evening Updo", "تسريحة سهرة", 60, 20m),
                ("HAIR", "TREAT", "Keratin Treatment", "علاج الكيراتين", 120, 45m),
                ("COLOR", "ROOT", "Root Touch Up", "صبغ الجذور", 75, 22m),
                ("COLOR", "FULL", "Full Hair Color", "صبغ كامل", 120, 38m),
                ("COLOR", "BALAY", "Balayage", "بالياج", 180, 65m),
                ("NAILS", "MANI", "Classic Manicure", "مانيكير كلاسيكي", 40, 8m),
                ("NAILS", "PEDI", "Spa Pedicure", "باديكير سبا", 55, 12m),
                ("NAILS", "GEL", "Gel Polish", "طلاء جل", 50, 11m),
                ("NAILS", "NAILART", "Nail Art", "فن الأظافر", 35, 7m),
                ("FACIAL", "CLEAN", "Deep Cleansing Facial", "تنظيف عميق للبشرة", 60, 18m),
                ("FACIAL", "HYDRA", "Hydrating Facial", "ترطيب البشرة", 75, 26m),
                ("FACIAL", "GLOW", "Vitamin C Glow Facial", "إشراقة فيتامين سي", 60, 24m),
                ("MAKEUP", "DAY", "Day Makeup", "مكياج نهاري", 50, 18m),
                ("MAKEUP", "EVENING", "Evening Makeup", "مكياج سهرة", 75, 32m),
                ("BODY", "MASSAGE", "Relaxing Massage", "مساج استرخاء", 60, 25m),
                ("BODY", "SCRUB", "Body Scrub", "تقشير الجسم", 50, 20m),
                ("BRIDAL", "BRIDE", "Bridal Makeup", "مكياج العروس", 120, 95m),
                ("BRIDAL", "BRIDEHAIR", "Bridal Hair Styling", "تسريحة العروس", 100, 65m),
                ("RETAIL", "CONSULT", "Hair Care Consultation", "استشارة العناية بالشعر", 20, 0m)
            };
            var services = await db.Services.Where(x => x.SalonId == owner.SalonId)
                .ToDictionaryAsync(x => x.Code, token);
            var serviceImages = new Dictionary<string, string>
            {
                ["HAIR"] = "haircut.png", ["COLOR"] = "hair-color.png",
                ["NAILS"] = "nails.png", ["FACIAL"] = "facial.png",
                ["MAKEUP"] = "makeup.png", ["BODY"] = "body-care.png",
                ["BRIDAL"] = "bridal.png", ["RETAIL"] = "hair-product.png"
            };
            for (var i = 0; i < serviceData.Length; i++)
            {
                var item = serviceData[i];
                var imageUrl = $"/demo/{serviceImages[item.Category]}";
                if (services.TryGetValue(item.Code, out var existingService))
                {
                    if (string.IsNullOrWhiteSpace(existingService.ImageUrl)) existingService.ImageUrl = imageUrl;
                    continue;
                }
                var service = new SalonService
                {
                    SalonId = owner.SalonId, ServiceCategoryId = categories[item.Category].Id,
                    Code = item.Code, NameEnglish = item.English, NameArabic = item.Arabic,
                    ImageUrl = imageUrl, DurationMinutes = item.Minutes, Price = item.Price, DisplayOrder = i + 1,
                    CreatedByUserId = owner.Id
                };
                db.Services.Add(service);
                services.Add(item.Code, service);
            }
            await db.SaveChangesAsync(token);

            var customerNames = new[]
            {
                "Mariam Al Noor", "Layla Al Sabah", "Noor Al Faisal", "Hessa Al Rashid",
                "Fatima Al Salem", "Aisha Al Mansour", "Dana Al Ali", "Rana Al Qattan",
                "Reem Al Khaled", "Sara Al Mutairi", "Lulwa Al Faraj", "Amal Al Harbi",
                "Hind Al Qahtani", "Noura Al Hamad", "Dalia Al Omar", "Yasmin Al Wazzan",
                "Rasha Al Nasser", "Basma Al Haddad", "Jana Al Bader", "Rania Al Shammari"
            };
            var customers = await db.Customers.Where(x => x.SalonId == owner.SalonId)
                .ToDictionaryAsync(x => x.Code, token);
            for (var i = 0; i < 60; i++)
            {
                var code = $"DEMO-C{i + 1:000}";
                var firstName = customerNames[i % customerNames.Length].Split(' ')[0];
                var familyName = customerNames[(i + i / customerNames.Length * 7) % customerNames.Length];
                familyName = familyName[(familyName.IndexOf(' ') + 1)..];
                var fullName = $"{firstName} {familyName}";
                if (customers.TryGetValue(code, out var existingCustomer))
                {
                    existingCustomer.FullName = fullName;
                    continue;
                }
                var customer = new Customer
                {
                    SalonId = owner.SalonId, Code = code,
                    FullName = fullName,
                    MobileNormalized = $"965500{i + 1:00000}",
                    PreferredLanguageCode = i % 3 == 0 ? "ar" : "en",
                    Locality = i % 2 == 0 ? "Salmiya" : "Jabriya",
                    AdministrativeArea = "Hawalli", Notes = "Fictional demo customer",
                    CreatedByUserId = owner.Id
                };
                db.Customers.Add(customer);
                customers.Add(code, customer);
            }

            var staffNames = new (string English, string Arabic, string Role)[]
            {
                ("Nadia Hassan", "نادية حسن", "Senior Stylist"),
                ("Maya Farah", "مايا فرح", "Hair Colorist"),
                ("Rima Youssef", "ريما يوسف", "Hair Stylist"),
                ("Leena Omar", "لينا عمر", "Nail Technician"),
                ("Samar Ali", "سمر علي", "Nail Technician"),
                ("Hana Ibrahim", "هناء إبراهيم", "Skin Specialist"),
                ("Yara Khalil", "يارا خليل", "Makeup Artist"),
                ("Nour Mahmoud", "نور محمود", "Massage Therapist")
            };
            var employees = await db.Employees.Where(x => x.SalonId == owner.SalonId)
                .ToDictionaryAsync(x => x.Code, token);
            for (var i = 0; i < staffNames.Length; i++)
            {
                var code = $"DEMO-E{i + 1:00}";
                if (employees.ContainsKey(code)) continue;
                var employee = new EmployeeProfile
                {
                    SalonId = owner.SalonId, Code = code, NameEnglish = staffNames[i].English,
                    NameArabic = staffNames[i].Arabic, JobTitleEnglish = staffNames[i].Role,
                    HireDate = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-18 - i)),
                    IsBookable = true, CreatedByUserId = owner.Id
                };
                db.Employees.Add(employee);
                employees.Add(code, employee);
            }
            await db.SaveChangesAsync(token);

            foreach (var branch in branches)
            {
                foreach (var service in services.Values)
                    if (!await db.Set<BranchServiceAvailability>().AnyAsync(x => x.BranchId == branch.Id && x.ServiceId == service.Id, token))
                        db.Set<BranchServiceAvailability>().Add(new BranchServiceAvailability
                        {
                            SalonId = owner.SalonId, BranchId = branch.Id, ServiceId = service.Id,
                            CreatedByUserId = owner.Id
                        });
            }
            foreach (var (code, employee) in employees)
            {
                var index = int.Parse(code[^2..]) - 1;
                var primaryBranchId = branches[index % branches.Count].Id;
                foreach (var branch in branches)
                    if (!await db.EmployeeBranchAssignments.AnyAsync(x => x.EmployeeId == employee.Id && x.BranchId == branch.Id, token))
                        db.EmployeeBranchAssignments.Add(new EmployeeBranchAssignment
                        {
                            SalonId = owner.SalonId, EmployeeId = employee.Id, BranchId = branch.Id,
                            IsPrimary = branch.Id == primaryBranchId, CreatedByUserId = owner.Id
                        });
                var categoryCodes = index switch
                {
                    0 or 2 => new[] { "HAIR", "BRIDAL" },
                    1 => new[] { "COLOR", "HAIR" },
                    3 or 4 => new[] { "NAILS" },
                    5 => new[] { "FACIAL" },
                    6 => new[] { "MAKEUP", "BRIDAL" },
                    _ => new[] { "BODY" }
                };
                foreach (var service in services.Values.Where(x =>
                             categoryCodes.Contains(categories.First(c => c.Value.Id == x.ServiceCategoryId).Key)))
                    if (!await db.EmployeeSkills.AnyAsync(x => x.EmployeeId == employee.Id && x.ServiceId == service.Id, token))
                        db.EmployeeSkills.Add(new EmployeeSkill
                        {
                            SalonId = owner.SalonId, EmployeeId = employee.Id, ServiceId = service.Id,
                            ProficiencyLevel = index == 0 ? 5 : 4, IsBookable = true,
                            CreatedByUserId = owner.Id
                        });
                for (var day = 0; day < 7; day++)
                    if (day != 5)
                        foreach (var branch in branches)
                            if (!await db.EmployeeAvailabilityRules.AnyAsync(x => x.EmployeeId == employee.Id && x.BranchId == branch.Id && x.DayOfWeek == day, token))
                                db.EmployeeAvailabilityRules.Add(new EmployeeAvailabilityRule
                                {
                                    SalonId = owner.SalonId, EmployeeId = employee.Id, BranchId = branch.Id,
                                    DayOfWeek = day, StartTime = new TimeOnly(10, 0), EndTime = new TimeOnly(19, 0),
                                    EffectiveFrom = DateOnly.FromDateTime(DateTime.UtcNow.AddMonths(-1)),
                                    IsAvailable = true, CreatedByUserId = owner.Id
                                });
            }
            await db.SaveChangesAsync(token);

            var productData = new (string Code, string English, string Arabic, string Brand, decimal Cost, decimal Price)[]
            {
                ("SHAMPOO", "Hydrating Shampoo 300ml", "شامبو مرطب ٣٠٠ مل", "Luma Care", 3.5m, 8m),
                ("CONDITION", "Repair Conditioner 300ml", "بلسم ترميم ٣٠٠ مل", "Luma Care", 3.8m, 9m),
                ("MASK", "Argan Hair Mask 250ml", "ماسك الأرجان ٢٥٠ مل", "Luma Care", 5m, 12m),
                ("SERUM", "Gloss Hair Serum 50ml", "سيروم لمعان ٥٠ مل", "Luma Care", 4.2m, 11m),
                ("HEAT", "Heat Protection Spray 200ml", "بخاخ حماية الحرارة ٢٠٠ مل", "Luma Care", 4m, 10m),
                ("NAILOIL", "Cuticle Oil 15ml", "زيت الأظافر ١٥ مل", "Naila", 1.8m, 5m),
                ("HANDCREAM", "Hand Cream 75ml", "كريم اليدين ٧٥ مل", "Naila", 2m, 6m),
                ("POLISH", "Classic Nail Polish", "طلاء أظافر كلاسيكي", "Naila", 1.5m, 4.5m),
                ("CLEANSER", "Gentle Face Cleanser 200ml", "غسول وجه لطيف ٢٠٠ مل", "Safa Skin", 3.2m, 8m),
                ("MOISTURE", "Daily Moisturizer 50ml", "مرطب يومي ٥٠ مل", "Safa Skin", 5m, 13m),
                ("SUNSCREEN", "SPF 50 Sunscreen 50ml", "واقي شمس ٥٠ مل", "Safa Skin", 4.5m, 12m),
                ("FACEMASK", "Hydrating Face Mask", "قناع وجه مرطب", "Safa Skin", 2.2m, 6m)
            };
            var products = await db.Products.Where(x => x.SalonId == owner.SalonId)
                .ToDictionaryAsync(x => x.Code, token);
            foreach (var item in productData)
            {
                var code = $"DEMO-{item.Code}";
                var imageUrl = item.Brand.Contains("Skin", StringComparison.OrdinalIgnoreCase)
                    ? "/demo/skin-product.png" : "/demo/hair-product.png";
                if (products.TryGetValue(code, out var existingProduct))
                {
                    if (string.IsNullOrWhiteSpace(existingProduct.PrimaryImageUrl)) existingProduct.PrimaryImageUrl = imageUrl;
                    continue;
                }
                var product = new Product
                {
                    SalonId = owner.SalonId, Code = code, NameEnglish = item.English,
                    NameArabic = item.Arabic, Brand = item.Brand, UnitOfMeasure = "EA",
                    CostPrice = item.Cost, RetailPrice = item.Price, TrackStock = true,
                    PrimaryImageUrl = imageUrl, DisplayOrder = products.Count + 1, CreatedByUserId = owner.Id
                };
                db.Products.Add(product);
                products.Add(code, product);
            }
            await db.SaveChangesAsync(token);
            foreach (var branch in branches)
                foreach (var product in products.Values)
                {
                    if (!await db.BranchProductSettings.AnyAsync(x => x.BranchId == branch.Id && x.ProductId == product.Id, token))
                        db.BranchProductSettings.Add(new BranchProductSetting
                        {
                            SalonId = owner.SalonId, BranchId = branch.Id, ProductId = product.Id,
                            ReorderLevel = 5, IsAvailableForSale = true, CreatedByUserId = owner.Id
                        });
                }
            await db.SaveChangesAsync(token);

            var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3));
            for (var day = 0; day < 14; day++)
                for (var slot = 0; slot < 3; slot++)
                {
                    var number = $"DEMO-A{today.AddDays(day):yyyyMMdd}-{slot + 1}";
                    if (await db.Appointments.AnyAsync(x => x.SalonId == owner.SalonId && x.AppointmentNumber == number, token))
                        continue;
                    var employeeIndex = (day + slot) % staffNames.Length;
                    var employee = employees[$"DEMO-E{employeeIndex + 1:00}"];
                    var branch = branches[employeeIndex % branches.Count];
                    var service = employeeIndex switch
                    {
                        0 or 2 => services["CUT"], 1 => services["ROOT"],
                        3 or 4 => services["MANI"], 5 => services["CLEAN"],
                        6 => services["DAY"], _ => services["MASSAGE"]
                    };
                    var date = today.AddDays(day);
                    var localStart = new TimeOnly(11 + slot * 2, 0);
                    var localEnd = localStart.AddMinutes(service.DurationMinutes);
                    var start = date.ToDateTime(localStart).AddHours(-3);
                    var end = start.AddMinutes(service.DurationMinutes);
                    var status = day == 0 && slot == 0 ? AppointmentStatuses.Confirmed : AppointmentStatuses.Booked;
                    var appointment = new SalonAppointment
                    {
                        SalonId = owner.SalonId, BranchId = branch.Id, AppointmentNumber = number,
                        CustomerId = customers[$"DEMO-C{(day * 3 + slot) % 60 + 1:000}"].Id,
                        Source = AppointmentSources.Admin, Status = status,
                        LocalAppointmentDate = date, StartAtUtc = start, EndAtUtc = end,
                        TimeZoneIdSnapshot = "Asia/Kuwait", LocalStartTimeSnapshot = localStart,
                        LocalEndTimeSnapshot = localEnd, CreatedByUserId = owner.Id
                    };
                    var line = new AppointmentService
                    {
                        SalonId = owner.SalonId, ServiceId = service.Id,
                        ServiceCodeSnapshot = service.Code,
                        ServiceNameEnglishSnapshot = service.NameEnglish,
                        ServiceNameArabicSnapshot = service.NameArabic,
                        DurationMinutesSnapshot = service.DurationMinutes,
                        UnitPriceSnapshot = service.Price, LineStartAtUtc = start, LineEndAtUtc = end,
                        Status = AppointmentServiceStatuses.Pending, DisplayOrder = 1,
                        CreatedByUserId = owner.Id
                    };
                    line.Employees.Add(new AppointmentServiceEmployee
                    {
                        SalonId = owner.SalonId, EmployeeId = employee.Id, IsPrimary = true,
                        ContributionMethod = AppointmentContributionMethods.Percentage,
                        ContributionValue = 100m, AssignedStartAtUtc = start, AssignedEndAtUtc = end,
                        CreatedByUserId = owner.Id
                    });
                    appointment.Services.Add(line);
                    appointment.StatusHistory.Add(new AppointmentStatusHistory
                    {
                        SalonId = owner.SalonId, ToStatus = status,
                        ChangedByUserId = owner.Id, BranchIdSnapshot = branch.Id
                    });
                    db.Appointments.Add(appointment);
                }
            await db.SaveChangesAsync(token);
            await transaction.CommitAsync(token);
            return $"Kuwait demo: {branches.Count} branches, {categories.Count} categories, {services.Count} services, {customers.Count} customers, {employees.Count} employees, {products.Count} products, 42 upcoming appointments.";
        });
    }
}

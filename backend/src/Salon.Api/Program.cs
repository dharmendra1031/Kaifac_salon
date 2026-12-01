using System.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.RateLimiting;
using Salon.Api.Authentication;
using Salon.Api.Configuration;
using Salon.Api.Development;
using Salon.Api.Endpoints.Administration;
using Salon.Api.Endpoints.Appointments;
using Salon.Api.Endpoints.Authentication;
using Salon.Api.Endpoints.CustomerBenefits;
using Salon.Api.Endpoints.Customers;
using Salon.Api.Endpoints.CustomerApp;
using Salon.Api.Endpoints.EmployeeOperations;
using Salon.Api.Endpoints.Employees;
using Salon.Api.Endpoints.Inventory;
using Salon.Api.Endpoints.Loyalty;
using Salon.Api.Endpoints.Media;
using Salon.Api.Endpoints.Pos;
using Salon.Api.Endpoints.Products;
using Salon.Api.Endpoints.Reports;
using Salon.Api.Endpoints.ServicePackages;
using Salon.Api.Endpoints.Services;
using Salon.Api.Endpoints.Setup;
using Salon.Api.Endpoints.System;
using Salon.Api.ErrorHandling;
using Salon.Api.Reports;
using Salon.Application.Abstractions;
using Salon.Application.Common.Security;
using Salon.Application.Features.Authentication;
using Salon.Application.Features.InitialSetup;
using Salon.Application.Features.Reports;
using Salon.Infrastructure;
using Salon.Infrastructure.Configuration;
using Salon.Infrastructure.Persistence;
using Salon.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var siteEnvironmentPath = Path.Combine(AppContext.BaseDirectory, ".env");
string? loadedEnvironmentPath;
IReadOnlySet<string>? siteEnvironmentKeys = null;
if (File.Exists(siteEnvironmentPath))
{
    siteEnvironmentKeys = EnvironmentFileLoader.Load(siteEnvironmentPath, overrideExisting: true);
    loadedEnvironmentPath = siteEnvironmentPath;
}
else
{
    loadedEnvironmentPath = EnvironmentFileLoader.LoadFromCurrentDirectory();
}

if (args.Any(argument => string.Equals(
        argument, "--verify-day-closing-rdlc", StringComparison.OrdinalIgnoreCase)))
{
    ReportContractValidator.ValidateEmbeddedContracts();
    RdlcRenderVerifier.VerifyDayClosing();
    Console.WriteLine("Day Closing RDLC PDF verification passed.");
    return;
}

if (args.Any(argument =>
        string.Equals(
            argument,
            "--verify-rdlc-rendering",
            StringComparison.OrdinalIgnoreCase)))
{
    ReportContractValidator.ValidateEmbeddedContracts();

    var result = RdlcRenderVerifier.VerifyAll();

    Console.WriteLine(
        $"RDLC rendering verification passed. Reports: {result.ReportCount}; renders: {result.RenderCount}.");

    return;
}

var resetDevelopmentPassword = DevelopmentPasswordResetCommand.IsRequested(args);
var builder = WebApplication.CreateBuilder(
    resetDevelopmentPassword ? Array.Empty<string>() : args);

if (siteEnvironmentKeys?.Contains("ASPNETCORE_ENVIRONMENT") == true &&
    !string.Equals(builder.Environment.EnvironmentName,
        Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
        StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "The effective ASP.NET environment differs from this site's .env. Check DOTNET_ENVIRONMENT and startup arguments.");
}

if (!builder.Environment.IsDevelopment() &&
    !string.Equals(loadedEnvironmentPath, siteEnvironmentPath, StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException(
        "Production .env must be in the published API folder. Refusing to use another site's configuration.");
}

if (!builder.Environment.IsDevelopment())
{
    var requiredKeys = new[]
    {
        "ASPNETCORE_ENVIRONMENT", "ConnectionStrings__DefaultConnection",
        "Jwt__Issuer", "Jwt__Audience", "Jwt__Key", "Jwt__AccessTokenMinutes",
        "InitialSetup__Key", "Cors__AllowedOrigins__0"
    };
    var missingKeys = requiredKeys.Where(key => !siteEnvironmentKeys!.Contains(key)).ToArray();
    if (missingKeys.Length > 0)
        throw new InvalidOperationException(
            $"Production .env is missing required settings: {string.Join(", ", missingKeys)}.");
}

builder.Services.AddExceptionHandler<PosExceptionHandler>();
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserContext, HttpCurrentUserContext>();
builder.Services.AddScoped<JwtSessionValidator>();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.Configure<InitialSetupOptions>(
    builder.Configuration.GetSection(InitialSetupOptions.SectionName)
);
builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection(CorsOptions.SectionName));

var allowedOrigins = builder
    .Configuration.GetSection($"{CorsOptions.SectionName}:AllowedOrigins")
    .GetChildren()
    .Select(item => item.Value?.Trim())
    .Where(value => !string.IsNullOrWhiteSpace(value))
    .Select(value => value!)
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException(
        "CORS configuration is missing. Configure Cors__AllowedOrigins__0 with the admin frontend origin, for example http://localhost:5173."
    );
}

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        CorsOptions.AdminFrontendPolicy,
        policy => policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()
    );
});

var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
var jwtKey = builder.Configuration["Jwt:Key"];
var accessTokenMinutes = 0;
var accessTokenMinutesText = builder.Configuration["Jwt:AccessTokenMinutes"];

if (
    !string.IsNullOrWhiteSpace(accessTokenMinutesText)
    && !int.TryParse(accessTokenMinutesText, out accessTokenMinutes)
)
{
    throw new InvalidOperationException(
        "Jwt__AccessTokenMinutes must be a valid integer between 5 and 21600."
    );
}

if (
    string.IsNullOrWhiteSpace(jwtIssuer)
    || string.IsNullOrWhiteSpace(jwtAudience)
    || !SecretValueValidator.IsConfigured(jwtKey)
    || accessTokenMinutes is < 5 or > 21_600
)
{
    throw new InvalidOperationException(
        "JWT configuration is invalid. Configure Jwt__Issuer, Jwt__Audience, a non-placeholder Jwt__Key of at least 32 characters, and Jwt__AccessTokenMinutes between 5 and 21600."
    );
}

var configuredJwtIssuer = jwtIssuer!;
var configuredJwtAudience = jwtAudience!;
var configuredJwtKey = jwtKey!;

builder.Services.Configure<JwtOptions>(options =>
{
    options.Issuer = configuredJwtIssuer;
    options.Audience = configuredJwtAudience;
    options.Key = configuredJwtKey;
    options.AccessTokenMinutes = accessTokenMinutes;
});

builder.Services.AddSingleton<IAccessTokenGenerator, JwtAccessTokenGenerator>();

builder
    .Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.SaveToken = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = configuredJwtIssuer,
            ValidateAudience = true,
            ValidAudience = configuredJwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuredJwtKey)),
            ValidateLifetime = true,
            RequireExpirationTime = true,
            RequireSignedTokens = true,
            NameClaimType = "name",
            RoleClaimType = "role",
            ClockSkew = TimeSpan.FromMinutes(1),
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                if (context.Principal is null)
                {
                    context.Fail("The authenticated principal is unavailable.");
                    return;
                }

                var requestAborted = context.HttpContext.RequestAborted;
                var sessionValidator =
                    context.HttpContext.RequestServices.GetRequiredService<JwtSessionValidator>();
                bool isValid;
                try
                {
                    isValid = await sessionValidator.IsValidAsync(
                        context.Principal,
                        requestAborted
                    );
                }
                catch (OperationCanceledException) when (requestAborted.IsCancellationRequested)
                {
                    // The client disconnected while the session lookup was running. This is not
                    // an authentication failure, and the abandoned request needs no result.
                    context.NoResult();
                    return;
                }

                if (!isValid)
                {
                    context.Fail("The authenticated session is no longer active.");
                }
            },
        };
    });

builder.Services.AddAuthorization();
var developerAuthentication = DeveloperAuthentication.TryCreate(
    builder.Configuration, configuredJwtIssuer, configuredJwtAudience, configuredJwtKey);
if (developerAuthentication is not null)
{
    developerAuthentication.Register(builder.Services);
}
else if (string.Equals(builder.Configuration["DeveloperAuth:Enabled"], "true", StringComparison.OrdinalIgnoreCase))
{
    // An invalid optional developer configuration must not block normal salon operations.
    Console.Error.WriteLine("Developer authentication is disabled: invalid DeveloperAuth configuration.");
}

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("authentication", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true,
            }));
    options.AddPolicy("developer-authentication", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true,
            }));
    options.AddPolicy("public-catalog", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true,
            }));
});

var app = builder.Build();

if (resetDevelopmentPassword)
{
    await DevelopmentPasswordResetCommand.ExecuteAsync(app, args);
    return;
}

ReportContractValidator.ValidateEmbeddedContracts();

if (args.Any(argument => string.Equals(argument, "--seed-kuwait-demo", StringComparison.OrdinalIgnoreCase)))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Kuwait demo seeding is allowed only in Development.");
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
    var demoConnection = dbContext.Database.GetDbConnection();
    if (!demoConnection.DataSource.Contains("(localdb)", StringComparison.OrdinalIgnoreCase) ||
        !demoConnection.Database.StartsWith("KaifacSalon_Audit_", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Kuwait demo data requires an isolated LocalDB audit database.");
    await dbContext.Database.MigrateAsync();
    var masterSummary = await scope.ServiceProvider
        .GetRequiredService<KuwaitDemoSeeder>()
        .SeedAsync();
    var ownerId = await dbContext.AppUsers
        .AsNoTracking()
        .Where(item =>
            item.UserType == "OWNER" &&
            item.IsActive &&
            item.DeletedAtUtc == null &&
            item.Salon.Settings.CountryCode == "KW")
        .OrderBy(item => item.Id)
        .Select(item => item.Id)
        .FirstAsync();
    var operationalSummary = await scope.ServiceProvider
        .GetRequiredService<KuwaitOperationalDemoSeeder>()
        .SeedAsync(ownerId);
    Console.WriteLine(masterSummary);
    Console.WriteLine($"Operational demo: {operationalSummary}.");
    return;
}

if (args.Any(argument => string.Equals(argument, "--seed-kuwait-demo-local", StringComparison.OrdinalIgnoreCase)))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Local Kuwait demo seeding is allowed only in Development.");

    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
    var demoConnection = dbContext.Database.GetDbConnection();
    if (!demoConnection.DataSource.Contains("(localdb)", StringComparison.OrdinalIgnoreCase) ||
        !demoConnection.Database.Equals("KaifacSalon", StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            "Local Kuwait demo seeding requires the exact LocalDB database 'KaifacSalon'.");
    }

    await dbContext.Database.MigrateAsync();

    var foundationSeeder = scope.ServiceProvider.GetRequiredService<FoundationDataSeeder>();
    var foundationResult = await foundationSeeder.SeedAsync();
    await FoundationSeedIntegrityVerifier.VerifyAsync(dbContext, foundationResult);

    var initialSetup = scope.ServiceProvider.GetRequiredService<IInitialSetupService>();
    var setupStatus = await initialSetup.GetStatusAsync();
    string? generatedOwnerPassword = null;
    long ownerId;

    if (!setupStatus.IsSetupCompleted)
    {
        generatedOwnerPassword =
            $"Kf!{Convert.ToHexString(RandomNumberGenerator.GetBytes(12))}a1";

        var setup = await initialSetup.InitializeAsync(
            new InitializeSalonCommand(
                CountryCode: "KW",
                SalonCode: "KEIFAC",
                SalonName: "Keifac Salon Demo",
                BusinessPhone: "22224444",
                BusinessEmail: "hello@keifac.local",
                BranchCode: "SALMIYA",
                BranchName: "Salmiya Marina",
                BranchPhone: "22224445",
                BranchEmail: "salmiya@keifac.local",
                AddressLine1: "Salem Al Mubarak Street",
                AddressLine2: null,
                Locality: "Salmiya",
                AdministrativeArea: "Hawalli",
                PostalCode: null,
                OwnerName: "Keifac Demo Owner",
                OwnerEmail: "owner@keifac.local",
                OwnerPhone: "50000001",
                Password: generatedOwnerPassword,
                EnabledLanguageCodes: ["ar", "en"]));
        ownerId = setup.OwnerUserId;
    }
    else
    {
        ownerId = await dbContext.AppUsers
            .AsNoTracking()
            .Where(item =>
                item.UserType == "OWNER" &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                item.Salon.Settings.CountryCode == "KW")
            .OrderBy(item => item.Id)
            .Select(item => item.Id)
            .FirstOrDefaultAsync();

        if (ownerId <= 0)
        {
            throw new InvalidOperationException(
                "Existing setup is not an active Kuwait salon with an OWNER account.");
        }
    }

    await OwnerPermissionSynchronizer.SynchronizeAsync(dbContext);
    await StarterRoleSynchronizer.SynchronizeAsync(dbContext);

    var masterSummary = await scope.ServiceProvider
        .GetRequiredService<KuwaitDemoSeeder>()
        .SeedLocalDevelopmentAsync();
    var operationalSummary = await scope.ServiceProvider
        .GetRequiredService<KuwaitOperationalDemoSeeder>()
        .SeedAsync(ownerId);

    // Only the guarded local demo command replaces a forgotten demo login.
    if (generatedOwnerPassword is null)
    {
        var owner = await dbContext.AppUsers.Include(item => item.Salon)
            .SingleAsync(item => item.Id == ownerId);
        if (owner.Salon.Code != "KEIFAC" || owner.EmailNormalized != "owner@keifac.local")
            throw new InvalidOperationException("Local demo owner identity does not match the expected account.");

        generatedOwnerPassword = $"Kf!{Convert.ToHexString(RandomNumberGenerator.GetBytes(12))}a1";
        owner.PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>()
            .Hash(generatedOwnerPassword);
        await dbContext.SaveChangesAsync();
    }

    Console.WriteLine(
        $"Foundation demo prerequisites verified. Added: {foundationResult.Added}; updated: {foundationResult.Updated}.");
    Console.WriteLine(masterSummary);
    Console.WriteLine($"Operational demo: {operationalSummary}.");
    if (generatedOwnerPassword is not null)
    {
        Console.WriteLine("Local demo login:");
        Console.WriteLine("  Email: owner@keifac.local");
        Console.WriteLine($"  Password: {generatedOwnerPassword}");
        Console.WriteLine("Store this local demo password now; the next seed run will replace it.");
    }
    return;
}

if (args.Any(argument =>
        string.Equals(argument, "--seed-multi-branch-smoke", StringComparison.OrdinalIgnoreCase)))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Multi-branch smoke seeding is allowed only in Development.");

    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
    await dbContext.Database.MigrateAsync();
    var seed = await scope.ServiceProvider.GetRequiredService<MultiBranchSmokeSeeder>().SeedAsync();
    var authentication = scope.ServiceProvider.GetRequiredService<IAuthenticationService>();

    var primary = await authentication.GetCurrentUserAsync(seed.OwnerUserId, seed.PrimaryBranchId);
    var switched = await authentication.SwitchBranchAsync(seed.OwnerUserId, seed.SmokeBranchId);
    if (primary.Branches.Count < 2 ||
        switched.User.CurrentBranchId != seed.SmokeBranchId ||
        switched.User.DefaultBranchId != primary.DefaultBranchId ||
        switched.AccessToken.Length == 0)
        throw new InvalidOperationException("Multi-branch smoke verification failed.");

    try
    {
        await authentication.SwitchBranchAsync(seed.OwnerUserId, long.MaxValue);
        throw new InvalidOperationException("Unassigned branch switch unexpectedly succeeded.");
    }
    catch (AuthenticationAccountUnavailableException)
    {
    }

    var owner = await dbContext.AppUsers.AsNoTracking().SingleAsync(item => item.Id == seed.OwnerUserId);
    var httpContextAccessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
    httpContextAccessor.HttpContext = new DefaultHttpContext
    {
        User = new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim("sub", seed.OwnerUserId.ToString()),
            new Claim("salon_id", owner.SalonId.ToString()),
            new Claim("branch_id", seed.PrimaryBranchId.ToString())
        ], "ReportsSmoke"))
    };
    var reports = scope.ServiceProvider.GetRequiredService<IReportService>();
    var smokeTo = DateOnly.FromDateTime(DateTime.UtcNow);
    var smokeFrom = smokeTo.AddDays(-30);
    var smokeSnapshotUtc = DateTime.UtcNow;
    var reportKeys = ReportCatalog.All.SelectMany(category => category.Reports).Where(report => report.IsAvailable).Select(report => report.Key).ToArray();
    foreach (var reportKey in reportKeys)
    {
        var result = await reports.GetTabularReportAsync(reportKey, smokeFrom, smokeTo, smokeSnapshotUtc, 1, 25);
        if (result.ReportKey != reportKey || result.From != smokeFrom || result.To != smokeTo ||
            result.Page != 1 || result.PageSize != 25 || result.TotalCount < result.Rows.Count)
            throw new InvalidOperationException($"Report '{reportKey}' returned inconsistent result metadata.");
    }
    if (reportKeys.Length == 0)
        throw new InvalidOperationException("The report catalog does not contain any available reports.");

    var assignedBranchReport = await reports.GetTabularReportAsync(
        "daily-sales", smokeFrom, smokeTo, smokeSnapshotUtc, 1, 25,
        branchFilterId: seed.SmokeBranchId);
    if (assignedBranchReport.BranchId != seed.SmokeBranchId)
        throw new InvalidOperationException("Assigned report branch was not preserved in the response.");

    try
    {
        await reports.GetTabularReportAsync(
            "daily-sales", smokeFrom, smokeTo, smokeSnapshotUtc, 1, 25,
            branchFilterId: long.MaxValue);
        throw new InvalidOperationException("Unassigned report branch unexpectedly succeeded.");
    }
    catch (KeyNotFoundException)
    {
    }

    Console.WriteLine($"Multi-branch and {reportKeys.Length}-report smoke verification passed. Branch created: {seed.BranchCreated}.");
    return;
}

if (
    args.Any(argument =>
        string.Equals(argument, "--seed-foundation", StringComparison.OrdinalIgnoreCase)
    )
)
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
    const string expectedDatabaseOption = "--expected-database=";
    var expectedDatabaseArgument = args.FirstOrDefault(argument =>
        argument.StartsWith(expectedDatabaseOption, StringComparison.OrdinalIgnoreCase));
    var expectedDatabase = expectedDatabaseArgument?[expectedDatabaseOption.Length..].Trim();
    if (!app.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(expectedDatabase))
        throw new InvalidOperationException("Production foundation seed requires --expected-database=<database-name>.");

    var configuredDatabase = dbContext.Database.GetDbConnection().Database;
    if (new[] { "master", "model", "msdb", "tempdb" }.Contains(configuredDatabase, StringComparer.OrdinalIgnoreCase))
        throw new InvalidOperationException("Foundation seed cannot target a SQL Server system database.");
    if (!string.IsNullOrWhiteSpace(expectedDatabase) &&
        !string.Equals(configuredDatabase, expectedDatabase, StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException($"Configured database '{configuredDatabase}' does not match expected database '{expectedDatabase}'.");

    await dbContext.Database.MigrateAsync();

    var executionStrategy = dbContext.Database.CreateExecutionStrategy();
    var (result, ownerPermissionsAdded, starterRolesAdded) = await executionStrategy.ExecuteAsync(async () =>
    {
        await using var seedScope = app.Services.CreateAsyncScope();
        var seedDb = seedScope.ServiceProvider.GetRequiredService<SalonDbContext>();
        await using var transaction = await seedDb.Database.BeginTransactionAsync();
        var seedResult = await seedScope.ServiceProvider.GetRequiredService<FoundationDataSeeder>().SeedAsync();
        var ownerAdded = await OwnerPermissionSynchronizer.SynchronizeAsync(seedDb);
        var starterAdded = await StarterRoleSynchronizer.SynchronizeAsync(seedDb);
        await FoundationSeedIntegrityVerifier.VerifyAsync(seedDb, seedResult);
        await transaction.CommitAsync();
        return (seedResult, ownerAdded, starterAdded);
    });

    Console.WriteLine(
        $"Foundation seed completed and verified. Added: {result.Added}; updated: {result.Updated}; "
            + $"countries: {result.Countries}; languages: {result.Languages}; modules: {result.Modules}; "
            + $"dependencies: {result.ModuleDependencies}; payment methods: {result.PaymentMethods}; "
            + $"permissions: {result.Permissions}; settings: {result.SettingDefinitions}; "
            + $"owner permission assignments added: {ownerPermissionsAdded}; "
            + $"starter roles added: {starterRolesAdded}."
    );
    return;
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseExceptionHandler();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors(CorsOptions.AdminFrontendPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapSystemEndpoints();
app.MapInitialSetupEndpoints();
app.MapAuthenticationEndpoints();
if (developerAuthentication is not null)
{
    developerAuthentication.MapEndpoints(app);
    app.MapDeveloperModuleSnapshot(builder.Configuration["DeveloperAuth:ModuleSalonCode"]);
}
app.MapAdministrationEndpoints();
app.MapAdministrationModuleEndpoints();
app.MapFoundationSettingsEndpoints();
app.MapServiceManagementEndpoints();
app.MapServicePackageEndpoints();
app.MapCustomerManagementEndpoints();
app.MapCustomerCatalogEndpoints();
app.MapCustomerBookingEndpoints();
app.MapCustomerBenefitEndpoints();
app.MapCustomerLoyaltyEndpoints();
app.MapCustomerNotificationEndpoints();
app.MapCustomerAccountEndpoints();
app.MapCustomerPreferenceEndpoints();
app.MapCustomerOfferEndpoints();
app.MapMembershipPlanEndpoints();
app.MapMembershipSubscriptionEndpoints();
app.MapLoyaltyEndpoints();
app.MapMediaEndpoints();
app.MapEmployeeManagementEndpoints();
app.MapAttendanceEndpoints();
app.MapCommissionEndpoints();
app.MapPayrollEndpoints();
app.MapAppointmentManagementEndpoints();
app.MapProductManagementEndpoints();
app.MapInventoryWorkspaceOptionsEndpoints();
app.MapInventoryPurchaseEndpoints();
app.MapPosEndpoints();
app.MapPosCashRegisterVarianceEndpoints();
app.MapPosHeldBillEndpoints();
app.MapPosAppointmentPagingEndpoints();
app.MapReportEndpoints();

app.MapFallback((HttpContext context, IWebHostEnvironment environment) =>
{
    var path = context.Request.Path;
    if (path.StartsWithSegments("/api") ||
        path.StartsWithSegments("/health") ||
        path.StartsWithSegments("/uploads") ||
        path.StartsWithSegments("/developer"))
    {
        return Results.NotFound();
    }

    var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
    var index = Path.Combine(webRoot, path.StartsWithSegments("/pos") ? "pos" : "", "index.html");
    return File.Exists(index) ? Results.File(index, "text/html") : Results.NotFound();
});

app.Run();

using System.Text;
using System.Security.Claims;
using System.Threading.RateLimiting;
using KaifacSalon.Api.Authentication;
using KaifacSalon.Api.Configuration;
using KaifacSalon.Api.Endpoints.Administration;
using KaifacSalon.Api.Endpoints.Appointments;
using KaifacSalon.Api.Endpoints.Authentication;
using KaifacSalon.Api.Endpoints.CustomerBenefits;
using KaifacSalon.Api.Endpoints.Customers;
using KaifacSalon.Api.Endpoints.CustomerApp;
using KaifacSalon.Api.Endpoints.EmployeeOperations;
using KaifacSalon.Api.Endpoints.Employees;
using KaifacSalon.Api.Endpoints.Inventory;
using KaifacSalon.Api.Endpoints.Loyalty;
using KaifacSalon.Api.Endpoints.Media;
using KaifacSalon.Api.Endpoints.Pos;
using KaifacSalon.Api.Endpoints.Products;
using KaifacSalon.Api.Endpoints.Reports;
using KaifacSalon.Api.Endpoints.ServicePackages;
using KaifacSalon.Api.Endpoints.Services;
using KaifacSalon.Api.Endpoints.Setup;
using KaifacSalon.Api.Endpoints.System;
using KaifacSalon.Api.ErrorHandling;
using KaifacSalon.Application.Abstractions;
using KaifacSalon.Application.Common.Security;
using KaifacSalon.Application.Features.Authentication;
using KaifacSalon.Application.Features.Reports;
using KaifacSalon.Infrastructure;
using KaifacSalon.Infrastructure.Configuration;
using KaifacSalon.Infrastructure.Persistence;
using KaifacSalon.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

EnvironmentFileLoader.LoadFromCurrentDirectory();

var builder = WebApplication.CreateBuilder(args);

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
var accessTokenMinutes = 60;
var accessTokenMinutesText = builder.Configuration["Jwt:AccessTokenMinutes"];

if (
    !string.IsNullOrWhiteSpace(accessTokenMinutesText)
    && !int.TryParse(accessTokenMinutesText, out accessTokenMinutes)
)
{
    throw new InvalidOperationException(
        "Jwt__AccessTokenMinutes must be a valid integer between 5 and 1440."
    );
}

if (
    string.IsNullOrWhiteSpace(jwtIssuer)
    || string.IsNullOrWhiteSpace(jwtAudience)
    || !SecretValueValidator.IsConfigured(jwtKey)
    || accessTokenMinutes is < 5 or > 1440
)
{
    throw new InvalidOperationException(
        "JWT configuration is invalid. Configure Jwt__Issuer, Jwt__Audience, a non-placeholder Jwt__Key of at least 32 characters, and Jwt__AccessTokenMinutes between 5 and 1440."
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

                var sessionValidator =
                    context.HttpContext.RequestServices.GetRequiredService<JwtSessionValidator>();
                var isValid = await sessionValidator.IsValidAsync(
                    context.Principal,
                    context.HttpContext.RequestAborted
                );

                if (!isValid)
                {
                    context.Fail("The authenticated session is no longer active.");
                }
            },
        };
    });

builder.Services.AddAuthorization();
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

if (args.Any(argument =>
        string.Equals(argument, "--seed-multi-branch-smoke", StringComparison.OrdinalIgnoreCase)))
{
    if (!app.Environment.IsDevelopment())
        throw new InvalidOperationException("Multi-branch smoke seeding is allowed only in Development.");

    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<KaifacSalonDbContext>();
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
        await authentication.SwitchBranchAsync(seed.OwnerUserId, Guid.NewGuid());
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
    var reportKeys = ReportCatalog.All.SelectMany(category => category.Reports).Where(report => report.IsAvailable).Select(report => report.Key).ToArray();
    foreach (var reportKey in reportKeys)
        await reports.GetTabularReportAsync(reportKey, smokeFrom, smokeTo, 1, 25);
    if (reportKeys.Length != 29) throw new InvalidOperationException($"Expected 29 available reports, found {reportKeys.Length}.");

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
    var dbContext = scope.ServiceProvider.GetRequiredService<KaifacSalonDbContext>();
    await dbContext.Database.MigrateAsync();

    var seeder = scope.ServiceProvider.GetRequiredService<FoundationDataSeeder>();
    var result = await seeder.SeedAsync();
    var ownerPermissionsAdded = await OwnerPermissionSynchronizer.SynchronizeAsync(dbContext);
    await FoundationSeedIntegrityVerifier.VerifyAsync(dbContext, result);

    Console.WriteLine(
        $"Foundation seed completed and verified. Added: {result.Added}; updated: {result.Updated}; "
            + $"countries: {result.Countries}; languages: {result.Languages}; modules: {result.Modules}; "
            + $"dependencies: {result.ModuleDependencies}; payment methods: {result.PaymentMethods}; "
            + $"permissions: {result.Permissions}; settings: {result.SettingDefinitions}; "
            + $"owner permission assignments added: {ownerPermissionsAdded}."
    );
    return;
}

app.UseExceptionHandler();
app.UseStaticFiles();
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseCors(CorsOptions.AdminFrontendPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapSystemEndpoints();
app.MapInitialSetupEndpoints();
app.MapAuthenticationEndpoints();
app.MapAdministrationEndpoints();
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
app.MapReportEndpoints();

app.Run();

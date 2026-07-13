using System.Security.Claims;
using System.Text;
using KaifacSalon.Api.Configuration;
using KaifacSalon.Api.Endpoints.Setup;
using KaifacSalon.Application.Abstractions;
using KaifacSalon.Infrastructure;
using KaifacSalon.Infrastructure.Configuration;
using KaifacSalon.Infrastructure.Persistence;
using KaifacSalon.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

EnvironmentFileLoader.LoadFromCurrentDirectory();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserContext, HttpCurrentUserContext>();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services
    .AddOptions<InitialSetupOptions>()
    .Bind(builder.Configuration.GetSection(InitialSetupOptions.SectionName))
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.Key) && options.Key.Length >= 32,
        "InitialSetup:Key must be configured with at least 32 characters.")
    .ValidateOnStart();

var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];
var jwtKey = builder.Configuration["Jwt:Key"];

if (string.IsNullOrWhiteSpace(jwtIssuer) ||
    string.IsNullOrWhiteSpace(jwtAudience) ||
    string.IsNullOrWhiteSpace(jwtKey) ||
    jwtKey.Length < 32)
{
    throw new InvalidOperationException(
        "JWT configuration is missing. Copy .env.example to .env and configure Jwt__Issuer, Jwt__Audience and a Jwt__Key of at least 32 characters.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

if (args.Any(argument =>
        string.Equals(argument, "--seed-foundation", StringComparison.OrdinalIgnoreCase)))
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<KaifacSalonDbContext>();
    await dbContext.Database.MigrateAsync();

    var seeder = scope.ServiceProvider.GetRequiredService<FoundationDataSeeder>();
    var result = await seeder.SeedAsync();
    await FoundationSeedIntegrityVerifier.VerifyAsync(dbContext, result);

    Console.WriteLine(
        $"Foundation seed completed and verified. Added: {result.Added}; updated: {result.Updated}; " +
        $"countries: {result.Countries}; languages: {result.Languages}; modules: {result.Modules}; " +
        $"dependencies: {result.ModuleDependencies}; payment methods: {result.PaymentMethods}; " +
        $"permissions: {result.Permissions}; settings: {result.SettingDefinitions}.");
    return;
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", async (KaifacSalonDbContext dbContext, CancellationToken cancellationToken) =>
{
    var databaseAvailable = await dbContext.Database.CanConnectAsync(cancellationToken);
    return Results.Ok(new
    {
        status = databaseAvailable ? "healthy" : "degraded",
        database = databaseAvailable ? "sqlserver-connected" : "sqlserver-unavailable",
        timestampUtc = DateTime.UtcNow
    });
});

app.MapGet("/api/context", (ICurrentUserContext context) => Results.Ok(new
{
    context.UserId,
    context.BranchId,
    context.IsAuthenticated
})).RequireAuthorization();

app.MapInitialSetupEndpoints();

app.Run();

internal sealed class HttpCurrentUserContext(IHttpContextAccessor httpContextAccessor)
    : ICurrentUserContext
{
    private ClaimsPrincipal? User => httpContextAccessor.HttpContext?.User;

    public Guid? UserId => ParseGuidClaim(ClaimTypes.NameIdentifier);
    public Guid? BranchId => ParseGuidClaim("branch_id");
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    private Guid? ParseGuidClaim(string claimType)
    {
        var value = User?.FindFirstValue(claimType);
        return Guid.TryParse(value, out var id) ? id : null;
    }
}

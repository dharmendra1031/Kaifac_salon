using KaifacSalon.Infrastructure.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KaifacSalon.Infrastructure.Persistence;

public sealed class KaifacSalonDbContextFactory : IDesignTimeDbContextFactory<KaifacSalonDbContext>
{
    public KaifacSalonDbContext CreateDbContext(string[] args)
    {
        EnvironmentFileLoader.LoadFromCurrentDirectory();

        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "MySQL connection is not configured. Copy .env.example to .env and set ConnectionStrings__DefaultConnection.");
        }

        if (!connectionString.Contains("GuidFormat=", StringComparison.OrdinalIgnoreCase))
        {
            connectionString = connectionString.TrimEnd(';') + ";GuidFormat=Binary16;";
        }

        var optionsBuilder = new DbContextOptionsBuilder<KaifacSalonDbContext>();
        optionsBuilder.UseMySql(
            connectionString,
            new MySqlServerVersion(new Version(8, 4, 0)),
            options => options.EnableRetryOnFailure());

        return new KaifacSalonDbContext(optionsBuilder.Options);
    }
}

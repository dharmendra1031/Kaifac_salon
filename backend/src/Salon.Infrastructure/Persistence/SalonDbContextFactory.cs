using Salon.Infrastructure.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Salon.Infrastructure.Persistence;

public sealed class SalonDbContextFactory : IDesignTimeDbContextFactory<SalonDbContext>
{
    public SalonDbContext CreateDbContext(string[] args)
    {
        EnvironmentFileLoader.LoadFromCurrentDirectory();

        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "SQL Server connection is not configured. Copy .env.example to .env and set ConnectionStrings__DefaultConnection.");
        }

        var optionsBuilder = new DbContextOptionsBuilder<SalonDbContext>();
        optionsBuilder.UseSqlServer(
            connectionString,
            options =>
            {
                options.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null);
                options.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
            });

        return new SalonDbContext(optionsBuilder.Options);
    }
}

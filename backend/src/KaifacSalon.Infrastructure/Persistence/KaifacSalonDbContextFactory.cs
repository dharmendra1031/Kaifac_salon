using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KaifacSalon.Infrastructure.Persistence;

public sealed class KaifacSalonDbContextFactory : IDesignTimeDbContextFactory<KaifacSalonDbContext>
{
    public KaifacSalonDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("KAIFAC_MYSQL_CONNECTION")
            ?? "Server=localhost;Port=3306;Database=kaifac_salon;User=kaifac_app;Password=change_me_app;GuidFormat=Binary16;";

        var optionsBuilder = new DbContextOptionsBuilder<KaifacSalonDbContext>();
        optionsBuilder.UseMySql(
            connectionString,
            new MySqlServerVersion(new Version(8, 4, 0)),
            options => options.EnableRetryOnFailure());

        return new KaifacSalonDbContext(optionsBuilder.Options);
    }
}

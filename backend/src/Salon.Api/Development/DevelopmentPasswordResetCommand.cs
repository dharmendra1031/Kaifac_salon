using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salon.Application.Common.Security;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;

namespace Salon.Api.Development;

internal static class DevelopmentPasswordResetCommand
{
    private const string CommandName = "--reset-dev-password";
    private const string LoginOption = "--login";
    private const string PasswordEnvironmentVariable = "SALON_DEV_RESET_PASSWORD";

    public static bool IsRequested(IReadOnlyList<string> arguments) =>
        arguments.Any(argument =>
            string.Equals(argument, CommandName, StringComparison.OrdinalIgnoreCase));

    public static async Task ExecuteAsync(
        WebApplication app,
        IReadOnlyList<string> arguments)
    {
        if (!app.Environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Development password reset is available only when ASPNETCORE_ENVIRONMENT=Development.");
        }

        var login = GetRequiredOption(arguments, LoginOption);
        var password = Environment.GetEnvironmentVariable(PasswordEnvironmentVariable)
            ?? string.Empty;

        ValidatePassword(password);

        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SalonDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        var user = await FindUserAsync(dbContext, login);
        if (!user.IsActive || user.DeletedAtUtc is not null)
        {
            throw new InvalidOperationException(
                $"User '{user.FullName}' is inactive. Activate the account before resetting its password.");
        }

        user.PasswordHash = passwordHasher.Hash(password);
        user.AuthVersion = checked(user.AuthVersion + 1);

        dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = user.SalonId,
            UserId = user.Id,
            Action = "DEV_PASSWORD_RESET",
            EntityName = nameof(AppUser),
            EntityId = user.Id.ToString(),
            MetadataJson = JsonSerializer.Serialize(new
            {
                user.FullName,
                user.UserType,
                Login = user.EmailNormalized ?? user.PhoneNormalized
            })
        });

        await dbContext.SaveChangesAsync();

        Console.WriteLine("Development password reset completed.");
        Console.WriteLine($"  User ID: {user.Id}");
        Console.WriteLine($"  Name: {user.FullName}");
        Console.WriteLine($"  Type: {user.UserType}");
        Console.WriteLine("  Existing access tokens were invalidated.");
    }

    private static async Task<AppUser> FindUserAsync(
        SalonDbContext dbContext,
        string login)
    {
        var normalizedLogin = login.Trim();
        if (normalizedLogin.Length == 0)
        {
            throw new InvalidOperationException("A login email or phone number is required.");
        }

        IQueryable<AppUser> query = dbContext.AppUsers;

        if (normalizedLogin.Contains('@'))
        {
            var email = normalizedLogin.ToLowerInvariant();
            query = query.Where(user => user.EmailNormalized == email);
        }
        else
        {
            var phone = new string(normalizedLogin.Where(char.IsDigit).ToArray());
            if (phone.Length == 0)
            {
                throw new InvalidOperationException(
                    "Phone login must contain at least one digit.");
            }

            query = query.Where(user => user.PhoneNormalized == phone);
        }

        var matches = await query
            .OrderBy(user => user.Id)
            .Take(2)
            .ToListAsync();

        return matches.Count switch
        {
            0 => throw new InvalidOperationException(
                $"No user was found for login '{normalizedLogin}'."),
            > 1 => throw new InvalidOperationException(
                $"More than one user matches login '{normalizedLogin}'. Review user data before resetting a password."),
            _ => matches[0]
        };
    }

    private static string GetRequiredOption(
        IReadOnlyList<string> arguments,
        string option)
    {
        for (var index = 0; index < arguments.Count - 1; index++)
        {
            if (!string.Equals(arguments[index], option, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var value = arguments[index + 1].Trim();
            if (value.Length > 0 && !value.StartsWith("--", StringComparison.Ordinal))
            {
                return value;
            }
        }

        throw new InvalidOperationException($"Required option '{option}' was not supplied.");
    }

    private static void ValidatePassword(string password)
    {
        if (password.Length < 10)
        {
            throw new InvalidOperationException(
                "New password must contain at least 10 characters.");
        }

        if (password.Length > 128)
        {
            throw new InvalidOperationException(
                "New password cannot exceed 128 characters.");
        }
    }
}

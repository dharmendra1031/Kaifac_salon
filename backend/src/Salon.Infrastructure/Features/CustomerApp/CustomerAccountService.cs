using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Application.Common.Security;
using Salon.Application.Features.Appointments;
using Salon.Application.Features.CustomerApp;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.CustomerApp;

public sealed class CustomerAccountService(
    SalonDbContext dbContext,
    ICustomerIdentityResolver identityResolver,
    IPasswordHasher passwordHasher) : ICustomerAccountService
{
    public async Task<RequestCustomerPasswordResetResult> RequestPasswordResetAsync(
        RequestCustomerPasswordResetCommand command,
        CancellationToken cancellationToken = default)
    {
        var publicChallengeId = Guid.NewGuid();
        var login = command.Login.Trim();
        if (login.Length is < 3 or > 255) return new(publicChallengeId);
        var normalized = login.Contains('@') ? login.ToLowerInvariant() : login;
        var user = await dbContext.AppUsers
            .Where(item => item.UserType == "CUSTOMER" && item.IsActive &&
                           item.DeletedAtUtc == null &&
                           (item.EmailNormalized == normalized || item.PhoneNormalized == normalized))
            .OrderBy(item => item.Id).FirstOrDefaultAsync(cancellationToken);
        if (user is null) return new(publicChallengeId);
        var recentCount = await dbContext.CustomerPasswordResetChallenges.CountAsync(
            item => item.UserId == user.Id && item.CreatedAtUtc >= DateTime.UtcNow.AddHours(-1),
            cancellationToken);
        if (recentCount >= 3) return new(publicChallengeId);

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var challenge = new CustomerPasswordResetChallenge
        {
            Id = publicChallengeId,
            SalonId = user.SalonId,
            UserId = user.Id,
            LoginNormalized = normalized,
            CodeHash = Hash(code),
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10)
        };
        dbContext.CustomerPasswordResetChallenges.Add(challenge);
        dbContext.OutboxMessages.Add(new OutboxMessage
        {
            MessageType = "CUSTOMER_PASSWORD_RESET_REQUESTED",
            PayloadJson = JsonSerializer.Serialize(new
            {
                challenge.SalonId,
                challenge.UserId,
                Destination = normalized,
                Code = code,
                challenge.ExpiresAtUtc
            }),
            OccurredAtUtc = DateTime.UtcNow,
            AvailableAtUtc = DateTime.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(publicChallengeId);
    }

    public async Task<VerifyCustomerPasswordResetResult> VerifyPasswordResetAsync(
        VerifyCustomerPasswordResetCommand command,
        CancellationToken cancellationToken = default)
    {
        var challenge = await dbContext.CustomerPasswordResetChallenges
            .SingleOrDefaultAsync(item => item.Id == command.ChallengeId, cancellationToken);
        if (challenge is null || challenge.ExpiresAtUtc <= DateTime.UtcNow ||
            challenge.ConsumedAtUtc != null || challenge.RevokedAtUtc != null ||
            challenge.FailedAttemptCount >= 5 || !FixedEquals(challenge.CodeHash, Hash(command.Code.Trim())))
        {
            if (challenge is not null && challenge.FailedAttemptCount < 5)
            {
                challenge.FailedAttemptCount++;
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            throw new CustomerAccountCredentialException();
        }
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        challenge.VerifiedAtUtc = DateTime.UtcNow;
        challenge.ResetTokenHash = Hash(token);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(challenge.Id, token);
    }

    public async Task CompletePasswordResetAsync(
        CompleteCustomerPasswordResetCommand command,
        CancellationToken cancellationToken = default)
    {
        CustomerAccountValidators.ValidatePassword(command.NewPassword);
        var challenge = await dbContext.CustomerPasswordResetChallenges
            .Include(item => item.User)
            .SingleOrDefaultAsync(item => item.Id == command.ChallengeId, cancellationToken);
        if (challenge is null || challenge.ExpiresAtUtc <= DateTime.UtcNow ||
            challenge.VerifiedAtUtc is null || challenge.ConsumedAtUtc != null ||
            challenge.RevokedAtUtc != null || challenge.ResetTokenHash is null ||
            !FixedEquals(challenge.ResetTokenHash, Hash(command.ResetToken.Trim())))
            throw new CustomerAccountCredentialException();
        challenge.User.PasswordHash = passwordHasher.Hash(command.NewPassword);
        challenge.User.AuthVersion = checked(challenge.User.AuthVersion + 1);
        challenge.ConsumedAtUtc = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangePasswordAsync(
        ChangeCustomerPasswordCommand command,
        CancellationToken cancellationToken = default)
    {
        CustomerAccountValidators.ValidatePassword(command.NewPassword);
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var user = await dbContext.AppUsers.SingleAsync(item => item.Id == identity.UserId, cancellationToken);
        if (!passwordHasher.Verify(command.CurrentPassword, user.PasswordHash))
            throw new CustomerAccountCredentialException();
        if (passwordHasher.Verify(command.NewPassword, user.PasswordHash))
            throw new CustomerBookingValidationException(
                new Dictionary<string, string[]> { ["newPassword"] = ["New password must be different from the current password."] });
        user.PasswordHash = passwordHasher.Hash(command.NewPassword);
        user.AuthVersion = checked(user.AuthVersion + 1);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(
        DeactivateCustomerAccountCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Reason) || command.Reason.Trim().Length > 500)
            throw new CustomerBookingValidationException(
                new Dictionary<string, string[]> { ["reason"] = ["A reason up to 500 characters is required."] });
        var identity = await identityResolver.ResolveAsync(cancellationToken);
        var user = await dbContext.AppUsers.SingleAsync(item => item.Id == identity.UserId, cancellationToken);
        if (!passwordHasher.Verify(command.Password, user.PasswordHash))
            throw new CustomerAccountCredentialException();
        var hasUpcoming = await dbContext.Appointments.AsNoTracking().AnyAsync(
            item => item.SalonId == identity.SalonId && item.CustomerId == identity.CustomerId &&
                    item.EndAtUtc >= DateTime.UtcNow &&
                    (item.Status == AppointmentStatuses.Booked || item.Status == AppointmentStatuses.Confirmed),
            cancellationToken);
        if (hasUpcoming)
            throw new CustomerBookingConflictException(
                "Cancel upcoming appointments before deactivating the account.");
        user.IsActive = false;
        user.DeletedAtUtc = DateTime.UtcNow;
        await dbContext.CustomerDeviceRegistrations
            .Where(item => item.SalonId == identity.SalonId && item.CustomerId == identity.CustomerId)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(item => item.IsActive, false)
                .SetProperty(item => item.DeletedAtUtc, DateTime.UtcNow), cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string Hash(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static bool FixedEquals(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(
            Convert.FromHexString(left), Convert.FromHexString(right));
}

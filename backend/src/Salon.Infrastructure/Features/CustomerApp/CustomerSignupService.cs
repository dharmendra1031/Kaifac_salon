using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Salon.Application.Common.Security;
using Salon.Application.Features.Authentication;
using Salon.Application.Features.CustomerApp;
using Salon.Application.Features.Customers;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.CustomerApp;

public sealed class CustomerSignupService(
    SalonDbContext dbContext,
    IPasswordHasher passwordHasher,
    IAuthenticationService authenticationService,
    IConfiguration configuration) : ICustomerSignupService
{
    private const string MobileEnabledKey = "customer_signup.mobile_otp_enabled";
    private const string ActivationEnabledKey = "customer_signup.activation_code_enabled";
    private const string CustomerRoleCode = "CUSTOMER_APP_USER";
    private static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan OtpResendCooldown = TimeSpan.FromSeconds(30);

    public async Task<CustomerSignupOptionsResult> GetOptionsAsync(
        string? salonCode, CancellationToken cancellationToken = default)
    {
        var salon = await FindSalonAsync(salonCode, cancellationToken);
        return await LoadOptionsAsync(salon.Id, cancellationToken);
    }

    public async Task<RequestCustomerSignupOtpResult> RequestOtpAsync(
        RequestCustomerSignupOtpCommand command, CancellationToken cancellationToken = default)
    {
        var salon = await FindSalonAsync(command.SalonCode, cancellationToken);
        var options = await LoadOptionsAsync(salon.Id, cancellationToken);
        if (!options.MobileOtpEnabled)
            throw new CustomerSignupUnavailableException("Mobile OTP signup is disabled for this salon.");

        var phone = await NormalizeSignupPhoneAsync(salon.Id, command.Mobile, cancellationToken);
        if (await dbContext.AppUsers.AnyAsync(item => item.SalonId == salon.Id &&
                item.PhoneNormalized == phone.StoredDigits && item.DeletedAtUtc == null, cancellationToken))
            throw new CustomerSignupUnavailableException("An account already exists for this mobile number.");

        var branchId = await dbContext.Branches.AsNoTracking()
            .Where(item => item.SalonId == salon.Id && item.IsActive && item.DeletedAtUtc == null)
            .OrderBy(item => item.CreatedAtUtc).Select(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (branchId == 0)
            throw new CustomerSignupUnavailableException("No active branch is available.");

        var now = DateTime.UtcNow;
        var recent = await dbContext.CustomerSignupChallenges
            .Where(item => item.SalonId == salon.Id &&
                item.MobileNormalized == phone.StoredDigits &&
                item.CreatedAtUtc >= now.AddHours(-1))
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        if (recent.Count >= 5)
            throw new CustomerSignupUnavailableException("Too many verification requests. Try again later.");

        var latest = recent.FirstOrDefault();
        if (latest is not null && latest.CreatedAtUtc.Add(OtpResendCooldown) > now)
        {
            var retryAfter = Math.Max(1, (int)Math.Ceiling(
                (latest.CreatedAtUtc.Add(OtpResendCooldown) - now).TotalSeconds));
            throw new CustomerSignupUnavailableException(
                $"Please wait {retryAfter} seconds before requesting another verification code.");
        }

        var active = recent.Where(item => item.ConsumedAtUtc == null && item.RevokedAtUtc == null).ToArray();
        foreach (var item in active) item.RevokedAtUtc = now;

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var challenge = new CustomerSignupChallenge
        {
            SalonId = salon.Id,
            DefaultBranchId = branchId,
            MobileNormalized = phone.StoredDigits,
            CodeHash = Hash(code),
            ExpiresAtUtc = now.Add(OtpLifetime)
        };
        dbContext.CustomerSignupChallenges.Add(challenge);
        await dbContext.SaveChangesAsync(cancellationToken);

        dbContext.OutboxMessages.Add(new OutboxMessage
        {
            MessageType = "CUSTOMER_SIGNUP_OTP_REQUESTED",
            PayloadJson = JsonSerializer.Serialize(new
            {
                challenge.SalonId,
                challenge.Id,
                Destination = phone.E164,
                Code = code,
                challenge.ExpiresAtUtc
            })
        });
        await dbContext.SaveChangesAsync(cancellationToken);

        var exposeTestOtp = configuration.GetValue<bool>("CustomerSignup:ExposeTestOtp");
        return new(
            challenge.Id,
            challenge.ExpiresAtUtc,
            now.Add(OtpResendCooldown),
            exposeTestOtp ? code : null);
    }

    public async Task<VerifyCustomerSignupOtpResult> VerifyOtpAsync(
        VerifyCustomerSignupOtpCommand command, CancellationToken cancellationToken = default)
    {
        var challenge = await dbContext.CustomerSignupChallenges
            .SingleOrDefaultAsync(item => item.Id == command.ChallengeId, cancellationToken);
        if (challenge is null || challenge.ExpiresAtUtc <= DateTime.UtcNow ||
            challenge.ConsumedAtUtc != null || challenge.RevokedAtUtc != null ||
            challenge.FailedAttemptCount >= 5 ||
            !FixedEquals(challenge.CodeHash, Hash(command.Code.Trim())))
        {
            if (challenge is not null && challenge.FailedAttemptCount < 5)
            {
                challenge.FailedAttemptCount++;
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            throw new CustomerSignupCredentialException();
        }
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        challenge.VerifiedAtUtc = DateTime.UtcNow;
        challenge.RegistrationTokenHash = Hash(token);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(challenge.Id, token);
    }

    public async Task<LoginResult> CompleteAsync(
        CompleteCustomerSignupCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.Password) || command.Password.Length < 8)
            throw Validation("password", "Password must contain at least 8 characters.");

        var loginNormalized = string.Empty;
        var executionStrategy = dbContext.Database.CreateExecutionStrategy();
        await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            try
            {
                // Challenge ko transaction ke andar dobara read karte hain. Isse ek hi
                // verified challenge se do parallel customer accounts create nahi honge.
                var challenge = await dbContext.CustomerSignupChallenges
                    .SingleOrDefaultAsync(item => item.Id == command.ChallengeId, cancellationToken);
                if (challenge is null || challenge.ExpiresAtUtc <= DateTime.UtcNow ||
                    challenge.VerifiedAtUtc is null || challenge.ConsumedAtUtc != null ||
                    challenge.RevokedAtUtc != null || challenge.RegistrationTokenHash is null ||
                    !FixedEquals(challenge.RegistrationTokenHash, Hash(command.RegistrationToken.Trim())))
                    throw new CustomerSignupCredentialException();

                var options = await LoadOptionsAsync(challenge.SalonId, cancellationToken);
                if (!options.MobileOtpEnabled)
                    throw new CustomerSignupUnavailableException("Mobile OTP signup is disabled for this salon.");

                if (await dbContext.AppUsers.AnyAsync(item => item.SalonId == challenge.SalonId &&
                        item.PhoneNormalized == challenge.MobileNormalized && item.DeletedAtUtc == null,
                        cancellationToken))
                    throw new CustomerSignupUnavailableException("An account already exists for this mobile number.");

                var name = string.IsNullOrWhiteSpace(command.FullName)
                    ? $"Customer {challenge.MobileNormalized[^Math.Min(4, challenge.MobileNormalized.Length)..]}"
                    : command.FullName.Trim();
                if (name.Length > 160)
                    throw Validation("fullName", "Name cannot exceed 160 characters.");

                var customer = new Customer
                {
                    SalonId = challenge.SalonId,
                    Code = $"CUS-PENDING-{challenge.Id}",
                    FullName = name,
                    MobileNormalized = challenge.MobileNormalized,
                    WhatsAppNormalized = NormalizeOptionalPhone(command.WhatsApp),
                    EmailNormalized = string.IsNullOrWhiteSpace(command.Email)
                        ? null
                        : command.Email.Trim().ToLowerInvariant(),
                    Gender = string.IsNullOrWhiteSpace(command.Gender)
                        ? null
                        : command.Gender.Trim().ToUpperInvariant(),
                    DateOfBirth = command.DateOfBirth,
                    PreferredLanguageCode = string.IsNullOrWhiteSpace(command.PreferredLanguageCode)
                        ? null
                        : command.PreferredLanguageCode.Trim().ToLowerInvariant()
                };
                dbContext.Customers.Add(customer);
                await dbContext.SaveChangesAsync(cancellationToken);

                // BIGINT IDENTITY milne ke baad stable human-readable code banta hai.
                customer.Code = $"CUS-{customer.Id:D8}";

                var role = await dbContext.Roles.SingleOrDefaultAsync(item =>
                    item.SalonId == challenge.SalonId &&
                    item.Code == CustomerRoleCode &&
                    item.DeletedAtUtc == null,
                    cancellationToken)
                    ?? new Role
                    {
                        SalonId = challenge.SalonId,
                        Code = CustomerRoleCode,
                        Name = "Customer app user"
                    };

                if (role.Id == 0)
                {
                    dbContext.Roles.Add(role);
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
                if (!role.IsActive)
                    throw new CustomerSignupUnavailableException("Customer app access is disabled.");

                var user = new AppUser
                {
                    SalonId = challenge.SalonId,
                    CustomerId = customer.Id,
                    FullName = customer.FullName,
                    EmailNormalized = customer.EmailNormalized,
                    PhoneNormalized = customer.MobileNormalized,
                    PasswordHash = passwordHasher.Hash(command.Password),
                    UserType = "CUSTOMER"
                };
                dbContext.AppUsers.Add(user);
                await dbContext.SaveChangesAsync(cancellationToken);

                var branches = await dbContext.Branches.AsNoTracking()
                    .Where(item => item.SalonId == challenge.SalonId &&
                                   item.IsActive &&
                                   item.DeletedAtUtc == null)
                    .Select(item => item.Id)
                    .ToListAsync(cancellationToken);
                if (branches.Count == 0)
                    throw new CustomerSignupUnavailableException("No active branch is available.");

                foreach (var branchId in branches)
                {
                    dbContext.UserBranchAccess.Add(new UserBranchAccess
                    {
                        UserId = user.Id,
                        BranchId = branchId,
                        IsDefault = branchId == challenge.DefaultBranchId
                    });
                }

                dbContext.UserRoleAssignments.Add(new UserRoleAssignment
                {
                    UserId = user.Id,
                    RoleId = role.Id,
                    SalonId = challenge.SalonId,
                    ScopeType = "SALON",
                    ScopeId = challenge.SalonId
                });

                challenge.ConsumedAtUtc = DateTime.UtcNow;
                dbContext.AuditLogs.Add(new AuditLog
                {
                    SalonId = challenge.SalonId,
                    BranchId = challenge.DefaultBranchId,
                    UserId = user.Id,
                    Action = "CUSTOMER_MOBILE_SIGNUP_COMPLETED",
                    EntityName = nameof(Customer),
                    EntityId = customer.Id.ToString()
                });

                await dbContext.SaveChangesAsync(cancellationToken);
                loginNormalized = challenge.MobileNormalized;
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                    // Original failure ko preserve karna hai; disposal final cleanup karega.
                }

                dbContext.ChangeTracker.Clear();
                throw;
            }
        });

        return await authenticationService.LoginAsync(
            new LoginCommand(loginNormalized, command.Password),
            cancellationToken);
    }

    private async Task<NormalizedSignupPhone> NormalizeSignupPhoneAsync(
        long salonId,
        string input,
        CancellationToken cancellationToken)
    {
        if (!CustomerPhoneText.IsPhoneLikeSearch(input))
            throw Validation("mobile", "Enter a valid mobile number.");

        var rules = await dbContext.Salons.AsNoTracking()
            .Where(item => item.Id == salonId)
            .Select(item => new
            {
                item.CountryProfile.PhoneCountryCode,
                item.CountryProfile.PhoneMaxLength
            })
            .SingleAsync(cancellationToken);

        var countryDigits = CustomerPhoneText.ExtractAsciiDigits(rules.PhoneCountryCode);
        var maximumLocalLength = rules.PhoneMaxLength ?? 30;
        if (countryDigits.Length == 0 || maximumLocalLength is < 1 or > 30)
            throw new CustomerSignupUnavailableException("Salon phone country configuration is invalid.");

        var storedDigits = CustomerPhoneText.NormalizeSearchDigits(
            input,
            rules.PhoneCountryCode,
            maximumLocalLength);
        var e164Digits = countryDigits + storedDigits;
        if (storedDigits.Length < 4 || storedDigits.Length > maximumLocalLength ||
            e164Digits.Length is < 8 or > 15 || e164Digits[0] == '0')
            throw Validation("mobile", "Enter a valid mobile number for the salon country.");

        return new(storedDigits, $"+{e164Digits}");
    }

    private async Task<CustomerSignupOptionsResult> LoadOptionsAsync(long salonId, CancellationToken token)
    {
        var definitions = await dbContext.SettingDefinitions.AsNoTracking()
            .Where(item => item.Key == MobileEnabledKey || item.Key == ActivationEnabledKey)
            .ToDictionaryAsync(item => item.Key, token);
        bool Value(string key)
        {
            if (!definitions.TryGetValue(key, out var definition)) return true;
            var setting = dbContext.SalonSettingValues.AsNoTracking()
                .FirstOrDefault(item => item.SalonId == salonId && item.SettingDefinitionId == definition.Id);
            return JsonSerializer.Deserialize<bool>(setting?.ValueJson ?? definition.DefaultValueJson ?? "true");
        }
        return new(Value(MobileEnabledKey), Value(ActivationEnabledKey));
    }

    private async Task<Salon.Domain.Entities.Salon> FindSalonAsync(string? code, CancellationToken token)
    {
        var normalized = code?.Trim().ToUpperInvariant();
        var query = dbContext.Salons.AsNoTracking().Where(item => item.IsActive && item.DeletedAtUtc == null);
        if (!string.IsNullOrWhiteSpace(normalized)) query = query.Where(item => item.Code == normalized);
        return await query.OrderBy(item => item.Id).FirstOrDefaultAsync(token)
            ?? throw new CustomerSignupUnavailableException("Salon is unavailable.");
    }

    private static string? NormalizeOptionalPhone(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : CustomerPhoneText.ExtractAsciiDigits(value);
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static bool FixedEquals(string left, string right) => CryptographicOperations.FixedTimeEquals(Convert.FromHexString(left), Convert.FromHexString(right));
    private static CustomerSignupValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) { [field] = [message] });

    private sealed record NormalizedSignupPhone(string StoredDigits, string E164);
}

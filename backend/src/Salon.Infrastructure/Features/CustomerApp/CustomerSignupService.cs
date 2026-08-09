using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salon.Application.Common.Security;
using Salon.Application.Features.Authentication;
using Salon.Application.Features.CustomerApp;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.CustomerApp;

public sealed class CustomerSignupService(
    SalonDbContext dbContext,
    IPasswordHasher passwordHasher,
    IAuthenticationService authenticationService) : ICustomerSignupService
{
    private const string MobileEnabledKey = "customer_signup.mobile_otp_enabled";
    private const string ActivationEnabledKey = "customer_signup.activation_code_enabled";
    private const string CustomerRoleCode = "CUSTOMER_APP_USER";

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
        var mobile = NormalizePhone(command.Mobile);
        if (mobile.Length is < 8 or > 15)
            throw Validation("mobile", "Enter a valid mobile number containing 8 to 15 digits.");
        if (await dbContext.AppUsers.AnyAsync(item => item.SalonId == salon.Id &&
                item.PhoneNormalized == mobile && item.DeletedAtUtc == null, cancellationToken))
            throw new CustomerSignupUnavailableException("An account already exists for this mobile number.");
        var branchId = await dbContext.Branches.AsNoTracking()
            .Where(item => item.SalonId == salon.Id && item.IsActive && item.DeletedAtUtc == null)
            .OrderBy(item => item.CreatedAtUtc).Select(item => item.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (branchId == Guid.Empty)
            throw new CustomerSignupUnavailableException("No active branch is available.");

        var now = DateTime.UtcNow;
        var existing = await dbContext.CustomerSignupChallenges.Where(item =>
            item.SalonId == salon.Id && item.MobileNormalized == mobile &&
            item.ConsumedAtUtc == null && item.RevokedAtUtc == null).ToListAsync(cancellationToken);
        if (existing.Count(item => item.CreatedAtUtc >= now.AddHours(-1)) >= 5)
            throw new CustomerSignupUnavailableException("Too many verification requests. Try again later.");
        foreach (var item in existing) item.RevokedAtUtc = now;

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var challenge = new CustomerSignupChallenge
        {
            SalonId = salon.Id,
            DefaultBranchId = branchId,
            MobileNormalized = mobile,
            CodeHash = Hash(code),
            ExpiresAtUtc = now.AddMinutes(10)
        };
        dbContext.CustomerSignupChallenges.Add(challenge);
        dbContext.OutboxMessages.Add(new OutboxMessage
        {
            MessageType = "CUSTOMER_SIGNUP_OTP_REQUESTED",
            PayloadJson = JsonSerializer.Serialize(new
            {
                challenge.SalonId,
                Destination = mobile,
                Code = code,
                challenge.ExpiresAtUtc
            })
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(challenge.Id, challenge.ExpiresAtUtc, code);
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
                item.PhoneNormalized == challenge.MobileNormalized && item.DeletedAtUtc == null, cancellationToken))
            throw new CustomerSignupUnavailableException("An account already exists for this mobile number.");

        var customerId = Guid.NewGuid();
        var name = string.IsNullOrWhiteSpace(command.FullName)
            ? $"Customer {challenge.MobileNormalized[^Math.Min(4, challenge.MobileNormalized.Length)..]}"
            : command.FullName.Trim();
        if (name.Length > 160) throw Validation("fullName", "Name cannot exceed 160 characters.");
        var customer = new Customer
        {
            Id = customerId,
            SalonId = challenge.SalonId,
            Code = $"CUS-{customerId:N}"[..24].ToUpperInvariant(),
            FullName = name,
            MobileNormalized = challenge.MobileNormalized,
            WhatsAppNormalized = NormalizeOptionalPhone(command.WhatsApp),
            EmailNormalized = string.IsNullOrWhiteSpace(command.Email) ? null : command.Email.Trim().ToLowerInvariant(),
            Gender = string.IsNullOrWhiteSpace(command.Gender) ? null : command.Gender.Trim().ToUpperInvariant(),
            DateOfBirth = command.DateOfBirth,
            PreferredLanguageCode = string.IsNullOrWhiteSpace(command.PreferredLanguageCode) ? null : command.PreferredLanguageCode.Trim().ToLowerInvariant()
        };
        dbContext.Customers.Add(customer);
        var role = await dbContext.Roles.SingleOrDefaultAsync(item => item.SalonId == challenge.SalonId &&
            item.Code == CustomerRoleCode && item.DeletedAtUtc == null, cancellationToken)
            ?? new Role { SalonId = challenge.SalonId, Code = CustomerRoleCode, Name = "Customer app user" };
        if (role.Id == Guid.Empty) dbContext.Roles.Add(role);
        if (!role.IsActive) throw new CustomerSignupUnavailableException("Customer app access is disabled.");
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
        var branches = await dbContext.Branches.AsNoTracking().Where(item =>
            item.SalonId == challenge.SalonId && item.IsActive && item.DeletedAtUtc == null)
            .Select(item => item.Id).ToListAsync(cancellationToken);
        foreach (var branchId in branches) dbContext.UserBranchAccess.Add(new UserBranchAccess
        {
            UserId = user.Id, BranchId = branchId, IsDefault = branchId == challenge.DefaultBranchId
        });
        dbContext.UserRoleAssignments.Add(new UserRoleAssignment
        {
            UserId = user.Id, RoleId = role.Id, SalonId = challenge.SalonId,
            ScopeType = "SALON", ScopeId = challenge.SalonId
        });
        challenge.ConsumedAtUtc = DateTime.UtcNow;
        dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = challenge.SalonId, BranchId = challenge.DefaultBranchId,
            UserId = user.Id, Action = "CUSTOMER_MOBILE_SIGNUP_COMPLETED",
            EntityName = nameof(Customer), EntityId = customer.Id.ToString()
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return await authenticationService.LoginAsync(
            new LoginCommand(challenge.MobileNormalized, command.Password), cancellationToken);
    }

    private async Task<CustomerSignupOptionsResult> LoadOptionsAsync(Guid salonId, CancellationToken token)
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

    private static string NormalizePhone(string value) => new(value.Where(char.IsDigit).ToArray());
    private static string? NormalizeOptionalPhone(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : NormalizePhone(value);
    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static bool FixedEquals(string left, string right) => CryptographicOperations.FixedTimeEquals(Convert.FromHexString(left), Convert.FromHexString(right));
    private static CustomerSignupValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) { [field] = [message] });
}

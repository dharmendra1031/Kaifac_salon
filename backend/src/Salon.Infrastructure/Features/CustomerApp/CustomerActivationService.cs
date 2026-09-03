using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Application.Abstractions;
using Salon.Application.Common.Security;
using Salon.Application.Features.Authentication;
using Salon.Application.Features.CustomerApp;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.CustomerApp;

public sealed class CustomerActivationService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    IPasswordHasher passwordHasher,
    IAuthenticationService authenticationService) : ICustomerActivationService
{
    private const string CustomerRoleCode = "CUSTOMER_APP_USER";
    private static readonly TimeSpan ActivationLifetime = TimeSpan.FromHours(24);

    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
    private readonly IAuthenticationService _authenticationService = authenticationService;

    public async Task<CustomerActivationIssueResult> IssueAsync(
        IssueCustomerActivationCommand command,
        CancellationToken cancellationToken = default)
    {
        var scope = GetScope();
        if (command.CustomerId == 0)
            throw Validation("customerId", "A valid customer ID is required.");

        var customer = await _dbContext.Customers.SingleOrDefaultAsync(item =>
            item.Id == command.CustomerId &&
            item.SalonId == scope.SalonId &&
            item.IsActive &&
            item.DeletedAtUtc == null,
            cancellationToken)
            ?? throw new CustomerActivationNotFoundException("Active customer was not found.");

        if (await _dbContext.AppUsers.AnyAsync(item =>
            item.SalonId == scope.SalonId &&
            item.CustomerId == customer.Id &&
            item.DeletedAtUtc == null,
            cancellationToken))
            throw new CustomerActivationConflictException(
                "This customer already has an app account.");

        var defaultBranchId = scope.BranchId is long currentBranchId &&
            await IsActiveBranchAsync(scope.SalonId, currentBranchId, cancellationToken)
                ? currentBranchId
                : await _dbContext.Branches.AsNoTracking()
                    .Where(item =>
                        item.SalonId == scope.SalonId &&
                        item.IsActive &&
                        item.DeletedAtUtc == null)
                    .OrderBy(item => item.CreatedAtUtc)
                    .Select(item => item.Id)
                    .FirstOrDefaultAsync(cancellationToken);
        if (defaultBranchId == 0)
            throw new CustomerActivationConflictException("No active branch is available.");

        var now = DateTime.UtcNow;
        var existing = await _dbContext.CustomerActivations
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.CustomerId == customer.Id &&
                item.RedeemedAtUtc == null &&
                item.RevokedAtUtc == null)
            .ToListAsync(cancellationToken);
        foreach (var item in existing)
        {
            item.RevokedAtUtc = now;
            item.UpdatedAtUtc = now;
            item.UpdatedByUserId = scope.UserId;
        }

        var activationCode = Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        var activation = new CustomerActivation
        {
            SalonId = scope.SalonId,
            CustomerId = customer.Id,
            DefaultBranchId = defaultBranchId,
            TokenHash = HashToken(activationCode),
            ExpiresAtUtc = now.Add(ActivationLifetime),
            CreatedByUserId = scope.UserId,
        };
        _dbContext.CustomerActivations.Add(activation);
        AddAudit(scope.SalonId, defaultBranchId, scope.UserId,
            "CUSTOMER_APP_ACTIVATION_ISSUED", customer.Id, new { activation.ExpiresAtUtc });
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CustomerActivationIssueResult(
            customer.Id,
            customer.FullName,
            activationCode,
            activation.ExpiresAtUtc);
    }

    public async Task<LoginResult> ActivateAsync(
        ActivateCustomerAccountCommand command,
        CancellationToken cancellationToken = default)
    {
        CustomerActivationValidator.ValidateAndThrow(command);
        var now = DateTime.UtcNow;
        var tokenHash = HashToken(command.ActivationCode.Trim());
        var activation = await _dbContext.CustomerActivations
            .Include(item => item.Customer)
            .SingleOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken)
            ?? throw new CustomerActivationNotFoundException("Activation code is invalid.");

        var activationDefinition = await _dbContext.SettingDefinitions.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Key == "customer_signup.activation_code_enabled" &&
                item.IsActive && item.DeletedAtUtc == null, cancellationToken);
        if (activationDefinition is not null)
        {
            var configured = await _dbContext.SalonSettingValues.AsNoTracking()
                .Where(item => item.SalonId == activation.SalonId &&
                    item.SettingDefinitionId == activationDefinition.Id)
                .Select(item => item.ValueJson).FirstOrDefaultAsync(cancellationToken)
                ?? activationDefinition.DefaultValueJson ?? "true";
            if (!JsonSerializer.Deserialize<bool>(configured))
                throw new CustomerActivationConflictException(
                    "Activation-code signup is disabled for this salon.");
        }

        if (activation.RedeemedAtUtc.HasValue || activation.RevokedAtUtc.HasValue ||
            activation.ExpiresAtUtc <= now)
            throw new CustomerActivationConflictException(
                "Activation code has expired or is no longer valid.");
        if (!activation.Customer.IsActive || activation.Customer.DeletedAtUtc is not null)
            throw new CustomerActivationConflictException("Customer account is inactive.");
        if (await _dbContext.AppUsers.AnyAsync(item =>
            item.SalonId == activation.SalonId &&
            (item.CustomerId == activation.CustomerId ||
             item.PhoneNormalized == activation.Customer.MobileNormalized) &&
            item.DeletedAtUtc == null,
            cancellationToken))
            throw new CustomerActivationConflictException(
                "An app account already exists for this customer or phone number.");

        var branches = await _dbContext.Branches
            .Where(item =>
                item.SalonId == activation.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null)
            .OrderBy(item => item.Id == activation.DefaultBranchId ? 0 : 1)
            .ThenBy(item => item.CreatedAtUtc)
            .Select(item => item.Id)
            .ToListAsync(cancellationToken);
        if (branches.Count == 0 || !branches.Contains(activation.DefaultBranchId))
            throw new CustomerActivationConflictException(
                "The activation branch is no longer active.");

        var loginMobile = activation.Customer.MobileNormalized;
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);
            try
            {
                // Execution-strategy retries must reload tracked state after a rollback.
                // Rechecking inside the serializable transaction also prevents two
                // concurrent requests from redeeming the same activation code.
                var transactionActivation = await _dbContext.CustomerActivations
                    .Include(item => item.Customer)
                    .SingleOrDefaultAsync(item => item.TokenHash == tokenHash, cancellationToken)
                    ?? throw new CustomerActivationNotFoundException("Activation code is invalid.");
                if (transactionActivation.RedeemedAtUtc.HasValue ||
                    transactionActivation.RevokedAtUtc.HasValue ||
                    transactionActivation.ExpiresAtUtc <= now)
                    throw new CustomerActivationConflictException(
                        "Activation code has expired or is no longer valid.");
                if (await _dbContext.AppUsers.AnyAsync(item =>
                    item.SalonId == transactionActivation.SalonId &&
                    (item.CustomerId == transactionActivation.CustomerId ||
                     item.PhoneNormalized == transactionActivation.Customer.MobileNormalized) &&
                    item.DeletedAtUtc == null,
                    cancellationToken))
                    throw new CustomerActivationConflictException(
                        "An app account already exists for this customer or phone number.");

                var role = await _dbContext.Roles.SingleOrDefaultAsync(item =>
                    item.SalonId == transactionActivation.SalonId &&
                    item.Code == CustomerRoleCode &&
                    item.DeletedAtUtc == null,
                    cancellationToken);
                if (role is null)
                {
                    role = new Role
                    {
                        SalonId = transactionActivation.SalonId,
                        Code = CustomerRoleCode,
                        Name = "Customer app user",
                        Description = "Customer self-service mobile application role.",
                    };
                    _dbContext.Roles.Add(role);
                    await _dbContext.SaveChangesAsync(cancellationToken);
                }
                else if (!role.IsActive)
                {
                    throw new CustomerActivationConflictException(
                        "Customer app access is currently disabled.");
                }

                var user = new AppUser
                {
                    SalonId = transactionActivation.SalonId,
                    CustomerId = transactionActivation.CustomerId,
                    FullName = transactionActivation.Customer.FullName,
                    EmailNormalized = transactionActivation.Customer.EmailNormalized,
                    PhoneNormalized = transactionActivation.Customer.MobileNormalized,
                    AvatarUrl = transactionActivation.Customer.PhotoUrl,
                    PasswordHash = _passwordHasher.Hash(command.Password),
                    UserType = "CUSTOMER",
                };
                _dbContext.AppUsers.Add(user);
                await _dbContext.SaveChangesAsync(cancellationToken);

                foreach (var branchId in branches)
                    _dbContext.UserBranchAccess.Add(new UserBranchAccess
                    {
                        UserId = user.Id,
                        BranchId = branchId,
                        IsDefault = branchId == transactionActivation.DefaultBranchId,
                    });
                _dbContext.UserRoleAssignments.Add(new UserRoleAssignment
                {
                    UserId = user.Id,
                    RoleId = role.Id,
                    SalonId = transactionActivation.SalonId,
                    ScopeType = "SALON",
                    ScopeId = transactionActivation.SalonId,
                    IsActive = true,
                });
                transactionActivation.RedeemedAtUtc = now;
                transactionActivation.UpdatedAtUtc = now;
                AddAudit(transactionActivation.SalonId, transactionActivation.DefaultBranchId, user.Id,
                    "CUSTOMER_APP_ACCOUNT_ACTIVATED", transactionActivation.CustomerId, null);
                await _dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                try { await transaction.RollbackAsync(CancellationToken.None); } catch { }
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });

        return await _authenticationService.LoginAsync(
            new LoginCommand(loginMobile, command.Password),
            cancellationToken);
    }

    private (long UserId, long SalonId, long? BranchId) GetScope()
    {
        if (!_currentUserContext.IsAuthenticated ||
            _currentUserContext.UserId is not long userId ||
            _currentUserContext.SalonId is not long salonId)
            throw new CustomerActivationAuthenticationException();
        return (userId, salonId, _currentUserContext.BranchId);
    }

    private Task<bool> IsActiveBranchAsync(long salonId, long branchId,
        CancellationToken cancellationToken) =>
        _dbContext.Branches.AsNoTracking().AnyAsync(item =>
            item.Id == branchId && item.SalonId == salonId &&
            item.IsActive && item.DeletedAtUtc == null,
            cancellationToken);

    private static CustomerActivationValidationException Validation(string field, string message) =>
        new(new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [field] = [message],
        });

    private static string HashToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private void AddAudit(long salonId, long? branchId, long? userId,
        string action, long customerId, object? metadata) =>
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = salonId,
            BranchId = branchId,
            UserId = userId,
            Action = action,
            EntityName = nameof(Customer),
            EntityId = customerId.ToString(),
            MetadataJson = metadata is null ? null : JsonSerializer.Serialize(metadata),
        });
}

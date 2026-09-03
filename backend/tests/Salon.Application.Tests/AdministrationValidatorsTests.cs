using Salon.Application.Features.Administration;
using Xunit;

namespace Salon.Application.Tests;

public sealed class AdministrationValidatorsTests
{
    [Fact]
    public void Branch_scoped_role_on_default_branch_passes_validation()
    {
        var command = CreateUser(
            branches:
            [
                new AdministrationUserBranchInput(10, true),
                new AdministrationUserBranchInput(20, false)
            ],
            roles:
            [
                new AdministrationUserRoleInput(100, AdministrationScopeTypes.Branch, 10)
            ]);

        AdministrationValidators.ValidateAndThrow(command);
    }

    [Fact]
    public void Salon_scoped_role_covers_default_branch()
    {
        var command = CreateUser(
            branches:
            [
                new AdministrationUserBranchInput(10, true),
                new AdministrationUserBranchInput(20, false)
            ],
            roles:
            [
                new AdministrationUserRoleInput(100, AdministrationScopeTypes.Salon, null)
            ]);

        AdministrationValidators.ValidateAndThrow(command);
    }

    [Fact]
    public void Role_only_on_non_default_branch_is_rejected()
    {
        var command = CreateUser(
            branches:
            [
                new AdministrationUserBranchInput(10, true),
                new AdministrationUserBranchInput(20, false)
            ],
            roles:
            [
                new AdministrationUserRoleInput(100, AdministrationScopeTypes.Branch, 20)
            ]);

        var exception = Assert.Throws<AdministrationValidationException>(() =>
            AdministrationValidators.ValidateAndThrow(command));

        Assert.Contains(nameof(CreateAdministrationUserCommand.Roles), exception.Errors.Keys);
        Assert.Contains(
            exception.Errors[nameof(CreateAdministrationUserCommand.Roles)],
            message => message.Contains("default branch", StringComparison.OrdinalIgnoreCase));
    }

    private static CreateAdministrationUserCommand CreateUser(
        IReadOnlyCollection<AdministrationUserBranchInput> branches,
        IReadOnlyCollection<AdministrationUserRoleInput> roles) =>
        new(
            FullName: "Test Cashier",
            AvatarUrl: null,
            Email: "cashier@example.com",
            Phone: null,
            UserType: "RECEPTIONIST",
            Password: "secure-pass-123",
            Branches: branches,
            Roles: roles);
}

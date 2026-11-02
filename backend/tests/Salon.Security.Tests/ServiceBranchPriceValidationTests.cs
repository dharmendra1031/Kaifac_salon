using Salon.Application.Features.Services;
using Xunit;

namespace Salon.Security.Tests;

public sealed class ServiceBranchPriceValidationTests
{
    [Fact]
    public void CustomPriceCannotTargetAnInactiveBranch()
    {
        var command = NewCommand([new ServiceBranchPrice(2, 15m)]);

        var exception = Assert.Throws<ServiceManagementValidationException>(
            () => ServiceManagementValidators.ValidateAndThrow(command));

        Assert.Contains("branchPrices", exception.Errors.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void BaseModeNeedsNoCustomPriceRecord()
    {
        ServiceManagementValidators.ValidateAndThrow(NewCommand([]));
    }

    [Fact]
    public void DuplicateCustomPricesForTheSameBranchAreRejected()
    {
        var command = NewCommand([new ServiceBranchPrice(1, 15m), new ServiceBranchPrice(1, 16m)]);

        var exception = Assert.Throws<ServiceManagementValidationException>(
            () => ServiceManagementValidators.ValidateAndThrow(command));

        Assert.Contains("branchPrices", exception.Errors.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void CustomPriceForActiveBranchIsAccepted()
    {
        ServiceManagementValidators.ValidateAndThrow(NewCommand([new ServiceBranchPrice(1, 15m)]));
    }

    private static CreateSalonServiceCommand NewCommand(IReadOnlyCollection<ServiceBranchPrice> prices) =>
        new(1, "S1", "Haircut", "Haircut", null, null, null, 30, 12m, 0, [1], prices);
}

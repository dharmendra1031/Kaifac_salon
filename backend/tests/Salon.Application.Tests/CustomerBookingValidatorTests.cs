using Salon.Application.Features.CustomerApp;
using Xunit;

namespace Salon.Application.Tests;

public sealed class CustomerBookingValidatorTests
{
    private static readonly long BranchId = Random.Shared.NextInt64(1, long.MaxValue);
    private static readonly long ServiceId = Random.Shared.NextInt64(1, long.MaxValue);
    private static readonly long EmployeeId = Random.Shared.NextInt64(1, long.MaxValue);

    [Fact]
    public void Valid_create_booking_passes_validation()
    {
        CustomerBookingValidators.ValidateAndThrow(new CreateCustomerBookingCommand(
            BranchId,
            DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
            new TimeOnly(10, 0),
            [new CustomerBookingServiceSelection(ServiceId, EmployeeId)],
            "Please avoid fragranced products.",
            "mobile-create-1"));
    }

    [Fact]
    public void Duplicate_services_are_rejected()
    {
        var exception = Assert.Throws<CustomerBookingValidationException>(() =>
            CustomerBookingValidators.ValidateAndThrow(new CreateCustomerBookingCommand(
                BranchId,
                DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)),
                new TimeOnly(10, 0),
                [
                    new CustomerBookingServiceSelection(ServiceId, EmployeeId),
                    new CustomerBookingServiceSelection(ServiceId, EmployeeId)
                ],
                null,
                "mobile-create-2")));

        Assert.Contains("services", exception.Errors.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("ALL")]
    [InlineData("")]
    public void Unsupported_list_scope_is_rejected(string scope)
    {
        var exception = Assert.Throws<CustomerBookingValidationException>(() =>
            CustomerBookingValidators.ValidateAndThrow(
                new CustomerBookingListQuery(scope, 1, 20)));

        Assert.Contains("scope", exception.Errors.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void Slot_search_over_31_days_is_rejected()
    {
        var from = DateOnly.FromDateTime(DateTime.UtcNow);
        var exception = Assert.Throws<CustomerBookingValidationException>(() =>
            CustomerBookingValidators.ValidateAndThrow(
                new CustomerBookingSlotSearchCommand(
                    BranchId,
                    from,
                    from.AddDays(31),
                    [new CustomerBookingServiceSelection(ServiceId, null)])));

        Assert.Contains("to", exception.Errors.Keys, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void Cancel_requires_reason_and_version()
    {
        var exception = Assert.Throws<CustomerBookingValidationException>(() =>
            CustomerBookingValidators.ValidateAndThrow(
                new CancelCustomerBookingCommand(Random.Shared.NextInt64(1, long.MaxValue), 0, " ")));

        Assert.Contains("versionNumber", exception.Errors.Keys, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("reason", exception.Errors.Keys, StringComparer.OrdinalIgnoreCase);
    }
}

using KaifacSalon.Application.Features.CustomerApp;
using Xunit;

namespace KaifacSalon.Application.Tests;

public sealed class CustomerNotificationValidatorTests
{
    [Fact]
    public void ValidatePage_AcceptsSupportedRange() =>
        CustomerNotificationValidators.ValidatePage(1, 100);

    [Fact]
    public void ValidatePage_RejectsInvalidValues() =>
        Assert.Throws<CustomerBookingValidationException>(() =>
            CustomerNotificationValidators.ValidatePage(0, 101));

    [Fact]
    public void Normalize_TrimsAndNormalizesDeviceData()
    {
        var result = CustomerNotificationValidators.Normalize(
            new RegisterCustomerDeviceCommand(
                " installation-123 ", " android ",
                " abcdefghijklmnopqrstuvwxyz ", " 1.2.3 "));

        Assert.Equal("installation-123", result.InstallationId);
        Assert.Equal("ANDROID", result.Platform);
        Assert.Equal("abcdefghijklmnopqrstuvwxyz", result.PushToken);
        Assert.Equal("1.2.3", result.AppVersion);
    }

    [Fact]
    public void Normalize_RejectsUnsupportedPlatform() =>
        Assert.Throws<CustomerBookingValidationException>(() =>
            CustomerNotificationValidators.Normalize(
                new RegisterCustomerDeviceCommand(
                    "installation-123", "WINDOWS",
                    "abcdefghijklmnopqrstuvwxyz", null)));
}

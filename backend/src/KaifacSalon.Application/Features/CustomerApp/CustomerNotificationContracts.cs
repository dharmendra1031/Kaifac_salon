namespace KaifacSalon.Application.Features.CustomerApp;

public sealed record CustomerNotificationResult(
    Guid Id,
    string Type,
    string Title,
    string Message,
    string? ActionType,
    string? ActionReferenceId,
    DateTime OccurredAtUtc,
    DateTime? ReadAtUtc);

public sealed record CustomerNotificationPageResult(
    IReadOnlyCollection<CustomerNotificationResult> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    int UnreadCount);

public sealed record RegisterCustomerDeviceCommand(
    string InstallationId,
    string Platform,
    string PushToken,
    string? AppVersion);

public interface ICustomerNotificationService
{
    Task<CustomerNotificationPageResult> GetNotificationsAsync(
        int page, int pageSize, CancellationToken cancellationToken = default);
    Task MarkReadAsync(Guid notificationId, CancellationToken cancellationToken = default);
    Task MarkAllReadAsync(CancellationToken cancellationToken = default);
    Task RegisterDeviceAsync(RegisterCustomerDeviceCommand command, CancellationToken cancellationToken = default);
    Task RemoveDeviceAsync(string installationId, CancellationToken cancellationToken = default);
}

public static class CustomerNotificationValidators
{
    public static void ValidatePage(int page, int pageSize)
    {
        var errors = new Dictionary<string, string[]>();
        if (page < 1) errors["page"] = ["Page must be positive."];
        if (pageSize is < 1 or > 100) errors["pageSize"] = ["Page size must be between 1 and 100."];
        if (errors.Count > 0) throw new CustomerBookingValidationException(errors);
    }

    public static RegisterCustomerDeviceCommand Normalize(RegisterCustomerDeviceCommand command)
    {
        var installationId = command.InstallationId.Trim();
        var platform = command.Platform.Trim().ToUpperInvariant();
        var token = command.PushToken.Trim();
        var errors = new Dictionary<string, string[]>();
        if (installationId.Length is < 8 or > 160) errors["installationId"] = ["Installation id must be between 8 and 160 characters."];
        if (platform is not ("ANDROID" or "IOS")) errors["platform"] = ["Platform must be ANDROID or IOS."];
        if (token.Length is < 16 or > 500) errors["pushToken"] = ["Push token must be between 16 and 500 characters."];
        if (command.AppVersion?.Trim().Length > 50) errors["appVersion"] = ["App version cannot exceed 50 characters."];
        if (errors.Count > 0) throw new CustomerBookingValidationException(errors);
        return new RegisterCustomerDeviceCommand(
            installationId, platform, token,
            string.IsNullOrWhiteSpace(command.AppVersion) ? null : command.AppVersion.Trim());
    }
}

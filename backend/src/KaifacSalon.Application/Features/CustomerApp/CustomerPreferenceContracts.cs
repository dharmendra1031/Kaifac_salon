namespace KaifacSalon.Application.Features.CustomerApp;

public static class CustomerFavouriteTargetTypes
{
    public const string Service = "SERVICE";
    public const string Employee = "EMPLOYEE";
    public static readonly IReadOnlySet<string> All = new HashSet<string>([Service, Employee]);
}

public sealed record UpsertCustomerReviewCommand(Guid AppointmentId, int Rating, string? Comment);
public sealed record CustomerReviewResult(
    Guid Id, Guid AppointmentId, int Rating, string? Comment, DateTime UpdatedAtUtc);
public sealed record CustomerFavouriteResult(
    Guid Id, string TargetType, Guid TargetId, string NameEnglish, string NameArabic);

public interface ICustomerPreferenceService
{
    Task<CustomerReviewResult> UpsertReviewAsync(
        UpsertCustomerReviewCommand command, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<CustomerFavouriteResult>> GetFavouritesAsync(
        string? targetType, CancellationToken cancellationToken = default);
    Task<CustomerFavouriteResult> AddFavouriteAsync(
        string targetType, Guid targetId, CancellationToken cancellationToken = default);
    Task RemoveFavouriteAsync(
        string targetType, Guid targetId, CancellationToken cancellationToken = default);
}

public static class CustomerPreferenceValidators
{
    public static void ValidateReview(UpsertCustomerReviewCommand command)
    {
        var errors = new Dictionary<string, string[]>();
        if (command.AppointmentId == Guid.Empty) errors["appointmentId"] = ["Appointment is required."];
        if (command.Rating is < 1 or > 5) errors["rating"] = ["Rating must be between 1 and 5."];
        if (command.Comment?.Trim().Length > 2000) errors["comment"] = ["Comment cannot exceed 2000 characters."];
        if (errors.Count > 0) throw new CustomerBookingValidationException(errors);
    }

    public static string NormalizeTargetType(string? value)
    {
        var normalized = value?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!CustomerFavouriteTargetTypes.All.Contains(normalized))
            throw new CustomerBookingValidationException(
                new Dictionary<string, string[]> { ["targetType"] = ["Target type must be SERVICE or EMPLOYEE."] });
        return normalized;
    }
}

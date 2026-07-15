namespace KaifacSalon.Domain.Entities;

public sealed class SalonAppointment : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid BranchId { get; set; }
    public required string AppointmentNumber { get; set; }
    public Guid? CustomerId { get; set; }
    public string? GuestName { get; set; }
    public string? GuestMobileNormalized { get; set; }
    public required string Source { get; set; }
    public required string Status { get; set; }
    public DateOnly LocalAppointmentDate { get; set; }
    public DateTime StartAtUtc { get; set; }
    public DateTime EndAtUtc { get; set; }
    public required string TimeZoneIdSnapshot { get; set; }
    public TimeOnly LocalStartTimeSnapshot { get; set; }
    public TimeOnly LocalEndTimeSnapshot { get; set; }
    public string? Notes { get; set; }
    public string? CustomerNotesSnapshot { get; set; }
    public string? CancellationReason { get; set; }
    public string? NoShowReason { get; set; }
    public DateTime? CheckedInAtUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    public Salon Salon { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
    public Customer? Customer { get; set; }
    public ICollection<AppointmentService> Services { get; set; } = new List<AppointmentService>();
    public ICollection<AppointmentStatusHistory> StatusHistory { get; set; } = new List<AppointmentStatusHistory>();
}

public sealed class AppointmentService : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid AppointmentId { get; set; }
    public Guid ServiceId { get; set; }
    public required string ServiceCodeSnapshot { get; set; }
    public required string ServiceNameEnglishSnapshot { get; set; }
    public required string ServiceNameArabicSnapshot { get; set; }
    public int DurationMinutesSnapshot { get; set; }
    public decimal UnitPriceSnapshot { get; set; }
    public int Quantity { get; set; } = 1;
    public DateTime LineStartAtUtc { get; set; }
    public DateTime LineEndAtUtc { get; set; }
    public required string Status { get; set; }
    public int DisplayOrder { get; set; }
    public string? Notes { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    public SalonAppointment Appointment { get; set; } = null!;
    public SalonService Service { get; set; } = null!;
    public ICollection<AppointmentServiceEmployee> Employees { get; set; } =
        new List<AppointmentServiceEmployee>();
}

public sealed class AppointmentServiceEmployee : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid AppointmentServiceId { get; set; }
    public Guid EmployeeId { get; set; }
    public bool IsPrimary { get; set; }
    public string? RoleCode { get; set; }
    public required string ContributionMethod { get; set; }
    public decimal? ContributionValue { get; set; }
    public DateTime AssignedStartAtUtc { get; set; }
    public DateTime AssignedEndAtUtc { get; set; }
    public DateTime? DeletedAtUtc { get; set; }

    public AppointmentService AppointmentService { get; set; } = null!;
    public EmployeeProfile Employee { get; set; } = null!;
}

public sealed class AppointmentStatusHistory : Entity
{
    public Guid SalonId { get; set; }
    public Guid AppointmentId { get; set; }
    public string? FromStatus { get; set; }
    public required string ToStatus { get; set; }
    public string? Reason { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? ChangedByUserId { get; set; }
    public Guid BranchIdSnapshot { get; set; }
    public string? MetadataJson { get; set; }

    public SalonAppointment Appointment { get; set; } = null!;
}

public static class AppointmentSources
{
    public const string Admin = "ADMIN";
    public const string WalkIn = "WALK_IN";
    public const string CustomerApp = "CUSTOMER_APP";
    public const string OnlineBooking = "ONLINE_BOOKING";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Admin,
        WalkIn,
        CustomerApp,
        OnlineBooking
    };

    public static bool IsSupported(string? value) =>
        value is not null && All.Contains(value);
}

public static class AppointmentStatuses
{
    public const string Booked = "BOOKED";
    public const string Confirmed = "CONFIRMED";
    public const string CheckedIn = "CHECKED_IN";
    public const string InService = "IN_SERVICE";
    public const string Completed = "COMPLETED";
    public const string Cancelled = "CANCELLED";
    public const string NoShow = "NO_SHOW";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Booked,
        Confirmed,
        CheckedIn,
        InService,
        Completed,
        Cancelled,
        NoShow
    };

    public static readonly IReadOnlySet<string> Terminal = new HashSet<string>(StringComparer.Ordinal)
    {
        Completed,
        Cancelled,
        NoShow
    };

    public static bool IsSupported(string? value) =>
        value is not null && All.Contains(value);

    public static bool IsTerminal(string? value) =>
        value is not null && Terminal.Contains(value);
}

public static class AppointmentServiceStatuses
{
    public const string Pending = "PENDING";
    public const string InService = "IN_SERVICE";
    public const string Completed = "COMPLETED";
    public const string Cancelled = "CANCELLED";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Pending,
        InService,
        Completed,
        Cancelled
    };

    public static bool IsSupported(string? value) =>
        value is not null && All.Contains(value);
}

public static class AppointmentContributionMethods
{
    public const string Percentage = "PERCENTAGE";
    public const string RoleBased = "ROLE_BASED";
    public const string Individual = "INDIVIDUAL";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal)
    {
        Percentage,
        RoleBased,
        Individual
    };

    public static bool IsSupported(string? value) =>
        value is not null && All.Contains(value);
}

public static class AppointmentLifecycle
{
    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> AllowedTransitions =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal)
        {
            [AppointmentStatuses.Booked] = new HashSet<string>(StringComparer.Ordinal)
            {
                AppointmentStatuses.Confirmed,
                AppointmentStatuses.CheckedIn,
                AppointmentStatuses.Cancelled,
                AppointmentStatuses.NoShow
            },
            [AppointmentStatuses.Confirmed] = new HashSet<string>(StringComparer.Ordinal)
            {
                AppointmentStatuses.CheckedIn,
                AppointmentStatuses.Cancelled,
                AppointmentStatuses.NoShow
            },
            [AppointmentStatuses.CheckedIn] = new HashSet<string>(StringComparer.Ordinal)
            {
                AppointmentStatuses.InService,
                AppointmentStatuses.Cancelled
            },
            [AppointmentStatuses.InService] = new HashSet<string>(StringComparer.Ordinal)
            {
                AppointmentStatuses.Completed,
                AppointmentStatuses.Cancelled
            },
            [AppointmentStatuses.Completed] = new HashSet<string>(StringComparer.Ordinal),
            [AppointmentStatuses.Cancelled] = new HashSet<string>(StringComparer.Ordinal),
            [AppointmentStatuses.NoShow] = new HashSet<string>(StringComparer.Ordinal)
        };

    public static bool IsValidInitialStatus(string source, string status) =>
        status == AppointmentStatuses.Booked ||
        (source == AppointmentSources.WalkIn && status == AppointmentStatuses.CheckedIn);

    public static bool CanTransition(string fromStatus, string toStatus) =>
        AllowedTransitions.TryGetValue(fromStatus, out var allowed) && allowed.Contains(toStatus);
}

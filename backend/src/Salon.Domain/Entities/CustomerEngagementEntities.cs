namespace Salon.Domain.Entities;

public sealed class CustomerNotification : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid CustomerId { get; set; }
    public required string Type { get; set; }
    public required string Title { get; set; }
    public required string Message { get; set; }
    public string? ActionType { get; set; }
    public string? ActionReferenceId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public DateTime? ReadAtUtc { get; set; }
    public Customer Customer { get; set; } = null!;
}

public sealed class CustomerDeviceRegistration : MasterEntity
{
    public Guid SalonId { get; set; }
    public Guid CustomerId { get; set; }
    public required string InstallationId { get; set; }
    public required string Platform { get; set; }
    public required string PushToken { get; set; }
    public string? AppVersion { get; set; }
    public DateTime LastSeenAtUtc { get; set; }
    public Customer Customer { get; set; } = null!;
}

public sealed class CustomerPasswordResetChallenge : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid UserId { get; set; }
    public required string LoginNormalized { get; set; }
    public required string CodeHash { get; set; }
    public int FailedAttemptCount { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public string? ResetTokenHash { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public AppUser User { get; set; } = null!;
}

public sealed class CustomerSignupChallenge : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid DefaultBranchId { get; set; }
    public required string MobileNormalized { get; set; }
    public required string CodeHash { get; set; }
    public int FailedAttemptCount { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? VerifiedAtUtc { get; set; }
    public string? RegistrationTokenHash { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public Salon Salon { get; set; } = null!;
    public Branch DefaultBranch { get; set; } = null!;
}

public sealed class CustomerAppointmentReview : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid AppointmentId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public SalonAppointment Appointment { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
}

public sealed class CustomerFavourite : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid CustomerId { get; set; }
    public required string TargetType { get; set; }
    public Guid TargetId { get; set; }
    public Customer Customer { get; set; } = null!;
}

public sealed class CustomerOffer : MasterEntity
{
    public Guid SalonId { get; set; }
    public required string Code { get; set; }
    public required string NameEnglish { get; set; }
    public required string NameArabic { get; set; }
    public string? DescriptionEnglish { get; set; }
    public string? DescriptionArabic { get; set; }
    public required string DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public decimal? MaximumDiscount { get; set; }
    public decimal MinimumSpend { get; set; }
    public DateTime StartsAtUtc { get; set; }
    public DateTime EndsAtUtc { get; set; }
    public bool FirstBookingOnly { get; set; }
    public int? MaximumUsesPerCustomer { get; set; }
    public ICollection<CustomerOfferBranch> Branches { get; set; } = new List<CustomerOfferBranch>();
    public ICollection<CustomerOfferService> Services { get; set; } = new List<CustomerOfferService>();
}

public sealed class CustomerOfferBranch : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid OfferId { get; set; }
    public Guid BranchId { get; set; }
    public CustomerOffer Offer { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}

public sealed class CustomerOfferService : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid OfferId { get; set; }
    public Guid ServiceId { get; set; }
    public CustomerOffer Offer { get; set; } = null!;
    public SalonService Service { get; set; } = null!;
}

public sealed class CustomerOfferRedemption : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid OfferId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid? InvoiceId { get; set; }
    public decimal EligibleSubtotalSnapshot { get; set; }
    public decimal DiscountAmountSnapshot { get; set; }
    public DateTime RedeemedAtUtc { get; set; }
}

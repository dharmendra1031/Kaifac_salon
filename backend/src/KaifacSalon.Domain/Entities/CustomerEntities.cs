namespace KaifacSalon.Domain.Entities;

public sealed class Customer : MasterEntity
{
    public Guid SalonId { get; set; }
    public required string Code { get; set; }
    public required string FullName { get; set; }
    public string? PhotoUrl { get; set; }
    public required string MobileNormalized { get; set; }
    public string? WhatsAppNormalized { get; set; }
    public string? EmailNormalized { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? PreferredLanguageCode { get; set; }
    public string? AddressLine1 { get; set; }
    public string? AddressLine2 { get; set; }
    public string? Locality { get; set; }
    public string? AdministrativeArea { get; set; }
    public string? PostalCode { get; set; }
    public string? Notes { get; set; }
    public DateTime? LastVisitAtUtc { get; set; }
    public Salon Salon { get; set; } = null!;
}

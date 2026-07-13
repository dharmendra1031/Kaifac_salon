namespace KaifacSalon.Domain.Entities;

public sealed class DocumentSequence : AuditableEntity
{
    public Guid SalonId { get; set; }
    public Guid? BranchId { get; set; }
    public required string ScopeType { get; set; }
    public Guid ScopeId { get; set; }
    public required string DocumentType { get; set; }
    public required string Prefix { get; set; }
    public long CurrentValue { get; set; }
    public required string ResetPolicy { get; set; }
    public DateOnly? LastResetDate { get; set; }
    public Salon Salon { get; set; } = null!;
    public Branch? Branch { get; set; }
}

public sealed class AuditLog : Entity
{
    public Guid? SalonId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? UserId { get; set; }
    public required string Action { get; set; }
    public required string EntityName { get; set; }
    public string? EntityId { get; set; }
    public string? MetadataJson { get; set; }
    public string? IpAddress { get; set; }
}

public sealed class SettingChangeHistory : Entity
{
    public Guid SalonId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid? ChangedByUserId { get; set; }
    public required string SettingKey { get; set; }
    public string? OldValueJson { get; set; }
    public string? NewValueJson { get; set; }
    public string? Reason { get; set; }
    public string? IpAddress { get; set; }
}

public sealed class OutboxMessage : Entity
{
    public required string MessageType { get; set; }
    public required string PayloadJson { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime AvailableAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAtUtc { get; set; }
    public int RetryCount { get; set; }
    public string? LastError { get; set; }
}

public sealed class IdempotencyRecord : Entity
{
    public required string Scope { get; set; }
    public required string IdempotencyKey { get; set; }
    public required string RequestHash { get; set; }
    public int? ResponseStatusCode { get; set; }
    public string? ResponseBodyJson { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}

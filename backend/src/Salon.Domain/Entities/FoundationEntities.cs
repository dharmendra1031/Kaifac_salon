namespace Salon.Domain.Entities;

public abstract class Entity
{
    public long Id { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public long VersionNumber { get; set; } = 1;
}

public abstract class AuditableEntity : Entity
{
    public long? CreatedByUserId { get; set; }
    public long? UpdatedByUserId { get; set; }
}

public abstract class MasterEntity : AuditableEntity
{
    public bool IsActive { get; set; } = true;
    public DateTime? DeletedAtUtc { get; set; }
}

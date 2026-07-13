namespace KaifacSalon.Domain.Entities;

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public long VersionNumber { get; set; } = 1;
}

public abstract class AuditableEntity : Entity
{
    public Guid? CreatedByUserId { get; set; }
    public Guid? UpdatedByUserId { get; set; }
}

public abstract class MasterEntity : AuditableEntity
{
    public bool IsActive { get; set; } = true;
    public DateTime? DeletedAtUtc { get; set; }
}

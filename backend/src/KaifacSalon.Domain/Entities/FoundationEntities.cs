namespace KaifacSalon.Domain.Entities;

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}

public sealed class Salon : Entity
{
    public required string Name { get; set; }
    public string? NameAr { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
}

public sealed class Branch : Entity
{
    public Guid SalonId { get; set; }
    public required string Name { get; set; }
    public string? NameAr { get; set; }
    public string? TimeZoneId { get; set; }
    public bool IsActive { get; set; } = true;
    public Salon Salon { get; set; } = null!;
}

public sealed class AppUser : Entity
{
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<UserBranch> Branches { get; set; } = new List<UserBranch>();
    public ICollection<UserRole> Roles { get; set; } = new List<UserRole>();
}

public sealed class UserBranch
{
    public Guid UserId { get; set; }
    public Guid BranchId { get; set; }
    public bool IsDefault { get; set; }
    public AppUser User { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}

public sealed class Role : Entity
{
    public required string Code { get; set; }
    public required string Name { get; set; }
    public ICollection<UserRole> Users { get; set; } = new List<UserRole>();
    public ICollection<RolePermission> Permissions { get; set; } = new List<RolePermission>();
}

public sealed class Permission : Entity
{
    public required string Code { get; set; }
    public required string Name { get; set; }
    public ICollection<RolePermission> Roles { get; set; } = new List<RolePermission>();
}

public sealed class UserRole
{
    public Guid UserId { get; set; }
    public Guid RoleId { get; set; }
    public AppUser User { get; set; } = null!;
    public Role Role { get; set; } = null!;
}

public sealed class RolePermission
{
    public Guid RoleId { get; set; }
    public Guid PermissionId { get; set; }
    public Role Role { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}

public sealed class PaymentMethodSetting : Entity
{
    public Guid SalonId { get; set; }
    public Guid? BranchId { get; set; }
    public required string Code { get; set; }
    public required string DisplayName { get; set; }
    public bool IsEnabled { get; set; } = true;
    public int DisplayOrder { get; set; }
}

public sealed class TaxSetting : Entity
{
    public Guid SalonId { get; set; }
    public Guid? BranchId { get; set; }
    public required string Name { get; set; }
    public decimal Percentage { get; set; }
    public bool IsEnabled { get; set; }
    public bool PricesIncludeTax { get; set; }
}

public sealed class NotificationTemplate : Entity
{
    public Guid SalonId { get; set; }
    public Guid? BranchId { get; set; }
    public required string Code { get; set; }
    public required string Channel { get; set; }
    public required string LanguageCode { get; set; }
    public required string Body { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class AuditLog : Entity
{
    public Guid? UserId { get; set; }
    public Guid? BranchId { get; set; }
    public required string Action { get; set; }
    public required string EntityName { get; set; }
    public string? EntityId { get; set; }
    public string? MetadataJson { get; set; }
}

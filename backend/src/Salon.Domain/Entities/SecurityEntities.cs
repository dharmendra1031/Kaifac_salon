namespace Salon.Domain.Entities;

public sealed class AppUser : MasterEntity
{
    public string? AvatarUrl { get; set; }
    public long SalonId { get; set; }
    public long? EmployeeId { get; set; }
    public long? CustomerId { get; set; }
    public required string FullName { get; set; }
    public string? EmailNormalized { get; set; }
    public string? PhoneNormalized { get; set; }
    public required string PasswordHash { get; set; }
    public required string UserType { get; set; }
    public int AuthVersion { get; set; } = 1;
    public DateTime? LastLoginAtUtc { get; set; }
    public Salon Salon { get; set; } = null!;
    public ICollection<UserBranchAccess> BranchAccess { get; set; } = new List<UserBranchAccess>();
    public ICollection<UserRoleAssignment> RoleAssignments { get; set; } = new List<UserRoleAssignment>();
}

public sealed class CustomerActivation : AuditableEntity
{
    public long SalonId { get; set; }
    public long CustomerId { get; set; }
    public long DefaultBranchId { get; set; }
    public required string TokenHash { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RedeemedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public Customer Customer { get; set; } = null!;
    public Branch DefaultBranch { get; set; } = null!;
}

public sealed class UserBranchAccess
{
    public long UserId { get; set; }
    public long BranchId { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
    public AppUser User { get; set; } = null!;
    public Branch Branch { get; set; } = null!;
}

public sealed class Role : MasterEntity
{
    public long SalonId { get; set; }
    public required string Code { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public Salon Salon { get; set; } = null!;
    public ICollection<RolePermission> Permissions { get; set; } = new List<RolePermission>();
    public ICollection<UserRoleAssignment> UserAssignments { get; set; } = new List<UserRoleAssignment>();
}

public sealed class Permission : MasterEntity
{
    public required string Code { get; set; }
    public required string Name { get; set; }
    public string? ModuleCode { get; set; }
    public string? Description { get; set; }
    public ICollection<RolePermission> Roles { get; set; } = new List<RolePermission>();
}

public sealed class RolePermission
{
    public long RoleId { get; set; }
    public long PermissionId { get; set; }
    public Role Role { get; set; } = null!;
    public Permission Permission { get; set; } = null!;
}

public sealed class UserRoleAssignment : AuditableEntity
{
    public long UserId { get; set; }
    public long RoleId { get; set; }
    public long SalonId { get; set; }
    public long? BranchId { get; set; }
    public required string ScopeType { get; set; }
    public long ScopeId { get; set; }
    public bool IsActive { get; set; } = true;
    public AppUser User { get; set; } = null!;
    public Role Role { get; set; } = null!;
    public Salon Salon { get; set; } = null!;
    public Branch? Branch { get; set; }
}

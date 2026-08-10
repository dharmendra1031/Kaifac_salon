using Salon.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Salon.Infrastructure.Persistence.Configurations;

internal sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasAlternateKey(x => new { x.Id, x.SalonId });
        builder.HasIndex(x => new { x.SalonId, x.EmailNormalized })
            .IsUnique()
            .HasFilter("[email_normalized] IS NOT NULL");
        builder.HasIndex(x => new { x.SalonId, x.PhoneNormalized })
            .IsUnique()
            .HasFilter("[phone_normalized] IS NOT NULL");
        builder.HasIndex(x => new { x.SalonId, x.EmployeeId })
            .IsUnique()
            .HasFilter("[employee_id] IS NOT NULL");
        builder.HasIndex(x => new { x.SalonId, x.CustomerId })
            .IsUnique()
            .HasFilter("[customer_id] IS NOT NULL");
        builder.Property(x => x.FullName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.AvatarUrl).HasMaxLength(500);
        builder.Property(x => x.EmailNormalized).HasMaxLength(254);
        builder.Property(x => x.PhoneNormalized).HasMaxLength(30);
        builder.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
        builder.Property(x => x.UserType).HasMaxLength(30).IsRequired();
        builder.Property(x => x.AuthVersion).HasDefaultValue(1);
        builder.HasOne(x => x.Salon)
            .WithMany()
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class CustomerActivationConfiguration
    : IEntityTypeConfiguration<CustomerActivation>
{
    public void Configure(EntityTypeBuilder<CustomerActivation> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasIndex(x => new { x.CustomerId, x.RedeemedAtUtc, x.RevokedAtUtc });
        builder.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        builder.HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => new { x.CustomerId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.DefaultBranch)
            .WithMany()
            .HasForeignKey(x => new { x.DefaultBranchId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class UserBranchAccessConfiguration : IEntityTypeConfiguration<UserBranchAccess>
{
    public void Configure(EntityTypeBuilder<UserBranchAccess> builder)
    {
        builder.HasKey(x => new { x.UserId, x.BranchId });
        builder.HasIndex(x => new { x.BranchId, x.IsActive });
        builder.HasIndex(x => x.UserId)
            .IsUnique()
            .HasFilter("[is_default] = 1 AND [is_active] = 1");
        builder.HasOne(x => x.User)
            .WithMany(x => x.BranchAccess)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => x.BranchId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasAlternateKey(x => new { x.Id, x.SalonId });
        builder.HasIndex(x => new { x.SalonId, x.Code }).IsUnique();
        builder.Property(x => x.Code).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasOne(x => x.Salon)
            .WithMany()
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.ConfigureMasterEntity();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Code).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.ModuleCode).HasMaxLength(80);
        builder.Property(x => x.Description).HasMaxLength(500);
    }
}

internal sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.HasKey(x => new { x.RoleId, x.PermissionId });
        builder.HasOne(x => x.Role)
            .WithMany(x => x.Permissions)
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Permission)
            .WithMany(x => x.Roles)
            .HasForeignKey(x => x.PermissionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class UserRoleAssignmentConfiguration : IEntityTypeConfiguration<UserRoleAssignment>
{
    public void Configure(EntityTypeBuilder<UserRoleAssignment> builder)
    {
        builder.ConfigureAuditableEntity();
        builder.HasIndex(x => new { x.UserId, x.RoleId, x.ScopeType, x.ScopeId }).IsUnique();
        builder.HasIndex(x => new { x.SalonId, x.BranchId, x.IsActive });
        builder.Property(x => x.ScopeType).HasMaxLength(20).IsRequired();

        builder.HasOne(x => x.User)
            .WithMany(x => x.RoleAssignments)
            .HasForeignKey(x => new { x.UserId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Role)
            .WithMany(x => x.UserAssignments)
            .HasForeignKey(x => new { x.RoleId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Salon)
            .WithMany()
            .HasForeignKey(x => x.SalonId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Branch)
            .WithMany()
            .HasForeignKey(x => new { x.BranchId, x.SalonId })
            .HasPrincipalKey(x => new { x.Id, x.SalonId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
            table.HasCheckConstraint(
                "ck_user_role_assignment_scope",
                "([scope_type] = 'SALON' AND [branch_id] IS NULL AND [scope_id] = [salon_id]) OR " +
                "([scope_type] = 'BRANCH' AND [branch_id] IS NOT NULL AND [scope_id] = [branch_id])"));
    }
}

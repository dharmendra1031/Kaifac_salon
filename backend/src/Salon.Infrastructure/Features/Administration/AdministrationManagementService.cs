using Salon.Application.Abstractions;
using Salon.Application.Common.Security;
using Salon.Application.Features.Administration;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Administration;

/// <summary>
/// Composition root for administration operations.
/// Branches, roles, users, settings, assignment support, shared support and mapping
/// are grouped in adjacent responsibility-named partial files.
/// </summary>
public sealed partial class AdministrationManagementService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    IPasswordHasher passwordHasher)
    : IAdministrationManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
}

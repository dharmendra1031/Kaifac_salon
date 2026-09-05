using Salon.Application.Abstractions;
using Salon.Application.Common.Security;
using Salon.Application.Features.Administration;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Administration;

/// <summary>
/// Direct administration application service.
/// Business operations are grouped in responsibility-named partial files;
/// safety policies are explicit method calls instead of DI decorator chains.
/// </summary>
public sealed partial class AdministrationManagementService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext,
    IPasswordHasher passwordHasher,
    AdministrationOverviewReader overviewReader)
    : IAdministrationManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
    private readonly IPasswordHasher _passwordHasher = passwordHasher;
    private readonly AdministrationOverviewReader _overviewReader = overviewReader;
}

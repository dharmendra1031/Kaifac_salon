using Salon.Application.Abstractions;
using Salon.Application.Features.Employees;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Employees;

/// <summary>
/// Employee management implementation split by business responsibility.
/// See the responsibility-named partial files beside this file for profile,
/// availability, shifts, access, persistence, and mapping behavior.
/// </summary>
public sealed partial class EmployeeManagementService(
    SalonDbContext dbContext,
    ICurrentUserContext currentUserContext)
    : IEmployeeManagementService
{
    private readonly SalonDbContext _dbContext = dbContext;
    private readonly ICurrentUserContext _currentUserContext = currentUserContext;
}

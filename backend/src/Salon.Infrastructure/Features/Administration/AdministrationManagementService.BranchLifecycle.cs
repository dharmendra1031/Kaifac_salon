using Salon.Application.Features.Administration;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    private async Task SaveBranchChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            throw new AdministrationConflictException(
                "The branch could not be saved. Check that the branch code and related data are unique and valid.",
                exception);
        }
    }
}

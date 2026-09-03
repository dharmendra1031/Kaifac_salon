using Salon.Application.Features.Administration;

namespace Salon.Infrastructure.Features.Administration;

public sealed partial class AdministrationManagementService
{
    public Task<AdministrationOverviewResult> GetOverviewAsync(
        CancellationToken cancellationToken = default) =>
        _overviewReader.GetAsync(cancellationToken);
}

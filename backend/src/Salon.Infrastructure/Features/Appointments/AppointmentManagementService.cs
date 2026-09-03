using System.Text.Json;
using Salon.Application.Features.Appointments;
using Salon.Infrastructure.Persistence;

namespace Salon.Infrastructure.Features.Appointments;

/// <summary>
/// Composition root for appointment operations.
/// Queries, commands, lifecycle transitions, persistence helpers and mapping
/// are grouped in adjacent responsibility-named partial files.
/// </summary>
public sealed partial class AppointmentManagementService(
    SalonDbContext dbContext,
    AppointmentAccessService accessService,
    AppointmentRuntimeResolver runtimeResolver,
    AppointmentSchedulingService schedulingService)
    : IAppointmentManagementService
{
    private const string AppointmentDocumentType = "APPOINTMENT";
    private const string IdempotencyScopePrefix = "APPOINTMENT_CREATE";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly SalonDbContext _dbContext = dbContext;
    private readonly AppointmentAccessService _accessService = accessService;
    private readonly AppointmentRuntimeResolver _runtimeResolver = runtimeResolver;
    private readonly AppointmentSchedulingService _schedulingService = schedulingService;
}

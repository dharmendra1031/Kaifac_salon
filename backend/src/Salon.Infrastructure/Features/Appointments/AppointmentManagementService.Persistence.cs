using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Salon.Application.Features.Appointments;
using Salon.Domain.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Appointments;

public sealed partial class AppointmentManagementService
{
    private async Task<IdempotencyResolution> ResolveIdempotencyAsync(
        long salonId,
        string? key,
        string requestHash,
        CancellationToken cancellationToken)
    {
        if (key is null)
        {
            return new IdempotencyResolution(null, null);
        }

        var scope = $"{IdempotencyScopePrefix}:{salonId}";
        var existing = await _dbContext.IdempotencyRecords
            .SingleOrDefaultAsync(item =>
                item.Scope == scope &&
                item.IdempotencyKey == key,
                cancellationToken);
        if (existing is not null)
        {
            if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            {
                throw new AppointmentConflictException(
                    "The idempotency key was already used with a different appointment request.");
            }
            if (string.IsNullOrWhiteSpace(existing.ResponseBodyJson))
            {
                throw new AppointmentConflictException(
                    "The appointment request with this idempotency key is still being processed.");
            }

            try
            {
                var result = JsonSerializer.Deserialize<AppointmentDetailsResult>(
                    existing.ResponseBodyJson,
                    JsonOptions)
                    ?? throw new JsonException("Stored response was empty.");
                return new IdempotencyResolution(null, result);
            }
            catch (JsonException exception)
            {
                throw new AppointmentConflictException(
                    $"The stored appointment idempotency response is invalid: {exception.Message}");
            }
        }

        return new IdempotencyResolution(
            new IdempotencyRecord
            {
                Scope = scope,
                IdempotencyKey = key,
                RequestHash = requestHash,
                ExpiresAtUtc = DateTime.UtcNow.AddHours(24)
            },
            null);
    }

    private async Task<string> AllocateAppointmentNumberAsync(
        AppointmentScope scope,
        AppointmentBranchRuntime runtime,
        CancellationToken cancellationToken)
    {
        var sequence = await _dbContext.DocumentSequences
            .SingleOrDefaultAsync(item =>
                item.SalonId == scope.SalonId &&
                item.BranchId == runtime.BranchId &&
                item.ScopeType == "BRANCH" &&
                item.ScopeId == runtime.BranchId &&
                item.DocumentType == AppointmentDocumentType,
                cancellationToken)
            ?? throw new AppointmentConflictException(
                "Appointment document sequence is missing for this branch.");
        if (sequence.CurrentValue == long.MaxValue)
        {
            throw new AppointmentConflictException(
                "Appointment document sequence has reached its maximum value.");
        }

        sequence.CurrentValue += 1;
        sequence.UpdatedByUserId = scope.UserId;
        var prefix = sequence.Prefix.Trim().ToUpperInvariant();
        if (prefix.Length > 20)
        {
            prefix = prefix[..20];
        }
        var branchCode = runtime.BranchCode.Trim().ToUpperInvariant();
        if (branchCode.Length > 8)
        {
            branchCode = branchCode[..8];
        }
        return $"{prefix}-{branchCode}-{sequence.CurrentValue:D8}";
    }

    private static void AddPlannedServices(
        SalonAppointment appointment,
        AppointmentBuildPlan plan,
        long userId)
    {
        foreach (var plannedService in plan.Services)
        {
            var service = new AppointmentService
            {
                SalonId = appointment.SalonId,
                AppointmentId = appointment.Id,
                ServiceId = plannedService.Service.Id,
                ServiceCodeSnapshot = plannedService.Service.Code,
                ServiceNameEnglishSnapshot = plannedService.Service.NameEnglish,
                ServiceNameArabicSnapshot = plannedService.Service.NameArabic,
                DurationMinutesSnapshot = plannedService.DurationMinutes,
                UnitPriceSnapshot = plannedService.UnitPrice,
                Quantity = 1,
                LineStartAtUtc = plannedService.LineStartAtUtc,
                LineEndAtUtc = plannedService.LineEndAtUtc,
                Status = AppointmentServiceStatuses.Pending,
                DisplayOrder = plannedService.DisplayOrder,
                Notes = plannedService.Notes,
                CreatedByUserId = userId
            };
            foreach (var plannedEmployee in plannedService.Employees)
            {
                service.Employees.Add(new AppointmentServiceEmployee
                {
                    SalonId = appointment.SalonId,
                    AppointmentServiceId = service.Id,
                    EmployeeId = plannedEmployee.Employee.Id,
                    IsPrimary = plannedEmployee.IsPrimary,
                    RoleCode = plannedEmployee.RoleCode,
                    ContributionMethod = plannedEmployee.ContributionMethod,
                    ContributionValue = plannedEmployee.ContributionValue,
                    AssignedStartAtUtc = plannedService.LineStartAtUtc,
                    AssignedEndAtUtc = plannedService.LineEndAtUtc,
                    CreatedByUserId = userId
                });
            }
            appointment.Services.Add(service);
        }
    }

    private static void SoftDeleteCurrentServices(
        SalonAppointment appointment,
        long userId)
    {
        var now = DateTime.UtcNow;
        foreach (var service in appointment.Services.Where(item => item.DeletedAtUtc == null))
        {
            foreach (var employee in service.Employees.Where(item => item.DeletedAtUtc == null))
            {
                employee.DeletedAtUtc = now;
                employee.UpdatedByUserId = userId;
            }
            service.DeletedAtUtc = now;
            service.UpdatedByUserId = userId;
        }
    }

    private static void EnsureSchedulingMutable(SalonAppointment appointment)
    {
        if (AppointmentStatuses.IsTerminal(appointment.Status))
        {
            throw new AppointmentConflictException(
                "Completed, cancelled and no-show appointments cannot be edited or rescheduled.");
        }
        if (appointment.Status == AppointmentStatuses.InService)
        {
            throw new AppointmentConflictException(
                "An appointment already in service cannot be edited or rescheduled.");
        }
    }

    private IQueryable<SalonAppointment> AppointmentQuery(bool asTracking)
    {
        IQueryable<SalonAppointment> query = _dbContext.Appointments
            .Include(item => item.Branch)
            .Include(item => item.Customer)
            .Include(item => item.Services)
                .ThenInclude(item => item.Service)
            .Include(item => item.Services)
                .ThenInclude(item => item.Employees)
                    .ThenInclude(item => item.Employee)
            .Include(item => item.StatusHistory);
        return asTracking ? query : query.AsNoTracking();
    }

    private async Task<SalonAppointment> GetAppointmentEntityAsync(
        long salonId,
        long appointmentId,
        bool asTracking,
        CancellationToken cancellationToken) =>
        await AppointmentQuery(asTracking)
            .SingleOrDefaultAsync(item =>
                item.Id == appointmentId &&
                item.SalonId == salonId &&
                item.DeletedAtUtc == null,
                cancellationToken)
        ?? throw new AppointmentNotFoundException("Appointment was not found.");

    private async Task<AppointmentDetailsResult> ReloadDetailsAsync(
        long salonId,
        long appointmentId,
        CancellationToken cancellationToken)
    {
        var appointment = await GetAppointmentEntityAsync(
            salonId,
            appointmentId,
            asTracking: false,
            cancellationToken);
        return MapDetails(appointment);
    }

    private static string ComputeRequestHash(CreateAppointmentCommand command)
    {
        var payload = JsonSerializer.Serialize(new
        {
            command.BranchId,
            command.CustomerId,
            GuestName = NormalizeOptional(command.GuestName),
            GuestMobile = NormalizeOptional(command.GuestMobile),
            Source = command.Source.Trim().ToUpperInvariant(),
            command.LocalAppointmentDate,
            command.LocalStartTime,
            Notes = NormalizeOptional(command.Notes),
            CustomerNotes = NormalizeOptional(command.CustomerNotes),
            Services = command.Services.Select(service => new
            {
                service.ServiceId,
                Notes = NormalizeOptional(service.Notes),
                Employees = service.Employees.Select(employee => new
                {
                    employee.EmployeeId,
                    employee.IsPrimary,
                    RoleCode = NormalizeOptional(employee.RoleCode),
                    ContributionMethod = employee.ContributionMethod.Trim().ToUpperInvariant(),
                    employee.ContributionValue
                })
            })
        }, JsonOptions);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }

    private static string? NormalizeIdempotencyKey(string? value)
    {
        var normalized = NormalizeOptional(value);
        if (normalized?.Length > 160)
        {
            throw new AppointmentValidationException(
                new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                {
                    ["idempotencyKey"] = ["Idempotency key cannot exceed 160 characters."]
                });
        }
        return normalized;
    }

    private static string? NormalizeCode(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void EnsureVersion(long current, long requested)
    {
        if (current != requested)
        {
            throw new AppointmentConcurrencyException();
        }
    }

    private void SetOriginalVersion(Entity entity, long versionNumber) =>
        _dbContext.Entry(entity)
            .Property(item => item.VersionNumber)
            .OriginalValue = versionNumber;

    private async Task<T> ExecuteSerializableAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken)
    {
        var strategy = _dbContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);
            try
            {
                var result = await operation(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            }
            catch
            {
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                    // Preserve the original failure.
                }
                _dbContext.ChangeTracker.Clear();
                throw;
            }
        });
    }

    private async Task SaveWithConcurrencyHandlingAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AppointmentConcurrencyException();
        }
    }

    private async Task SaveWithWriteHandlingAsync(
        string duplicateMessage,
        CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AppointmentConcurrencyException();
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new AppointmentConflictException(duplicateMessage);
        }
    }

    private void AddAudit(
        AppointmentScope scope,
        long branchId,
        string action,
        SalonAppointment appointment,
        object metadata) =>
        _dbContext.AuditLogs.Add(new AuditLog
        {
            SalonId = scope.SalonId,
            BranchId = branchId,
            UserId = scope.UserId,
            Action = action,
            EntityName = nameof(SalonAppointment),
            EntityId = appointment.Id.ToString(),
            MetadataJson = JsonSerializer.Serialize(metadata, JsonOptions)
        });

    private void AddOutbox(string messageType, SalonAppointment appointment) =>
        _dbContext.OutboxMessages.Add(new OutboxMessage
        {
            MessageType = messageType,
            PayloadJson = JsonSerializer.Serialize(new
            {
                AppointmentId = appointment.Id,
                appointment.AppointmentNumber,
                appointment.SalonId,
                appointment.BranchId,
                appointment.CustomerId,
                appointment.Source,
                appointment.Status,
                appointment.LocalAppointmentDate,
                appointment.LocalStartTimeSnapshot,
                appointment.StartAtUtc,
                appointment.EndAtUtc
            }, JsonOptions),
            OccurredAtUtc = DateTime.UtcNow,
            AvailableAtUtc = DateTime.UtcNow
        });

    private sealed record IdempotencyResolution(
        IdempotencyRecord? Record,
        AppointmentDetailsResult? ReplayedResult);
}

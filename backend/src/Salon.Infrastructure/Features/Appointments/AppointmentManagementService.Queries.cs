using Salon.Application.Features.Appointments;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Appointments;

public sealed partial class AppointmentManagementService
{
    public async Task<AppointmentOptionsResult> GetOptionsAsync(
        long branchId,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        AppointmentAccessService.EnsureReadable(access, branchId);
        var runtime = await _runtimeResolver.ResolveBranchAsync(
            scope.SalonId,
            branchId,
            cancellationToken);
        var phoneRules = await _dbContext.Salons.AsNoTracking()
            .Where(item => item.Id == scope.SalonId)
            .Select(item => new { item.CountryProfile.PhoneCountryCode, item.CountryProfile.PhoneMinLength, item.CountryProfile.PhoneMaxLength })
            .SingleAsync(cancellationToken);

        var branches = await _dbContext.Branches
            .AsNoTracking()
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.IsActive &&
                item.DeletedAtUtc == null &&
                access.ReadableBranchIds.Contains(item.Id))
            .OrderBy(item => item.Name)
            .Select(item => new AppointmentBranchOptionResult(
                item.Id,
                item.Code,
                item.Name,
                access.ManageableBranchIds.Contains(item.Id) &&
                access.AssignableBranchIds.Contains(item.Id)))
            .ToListAsync(cancellationToken);
        var services = await _schedulingService.GetServiceOptionsAsync(
            scope.SalonId,
            runtime,
            cancellationToken);
        var employees = await _schedulingService.GetEmployeeOptionsAsync(
            scope.SalonId,
            branchId,
            cancellationToken);

        return new AppointmentOptionsResult(
            runtime.TodayLocalDate,
            runtime.TimeZoneId,
            runtime.SlotIntervalMinutes,
            runtime.AllowWalkIn,
            runtime.MaximumEmployeesPerService,
            runtime.DefaultContributionMethod,
            phoneRules.PhoneCountryCode,
            phoneRules.PhoneMinLength,
            phoneRules.PhoneMaxLength,
            branches,
            services,
            employees);
    }

    public async Task<AppointmentPageResult> GetAppointmentsAsync(
        AppointmentListQuery query,
        CancellationToken cancellationToken = default)
    {
        AppointmentManagementValidators.ValidateAndThrow(query);
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        if (query.BranchId is long branchId)
        {
            AppointmentAccessService.EnsureReadable(access, branchId);
        }

        var normalizedStatus = NormalizeCode(query.Status);
        var normalizedSource = NormalizeCode(query.Source);
        var normalizedSearch = NormalizeOptional(query.Search);
        var appointments = AppointmentQuery(asTracking: false)
            .Where(item =>
                item.SalonId == scope.SalonId &&
                item.DeletedAtUtc == null &&
                access.ReadableBranchIds.Contains(item.BranchId) &&
                item.LocalAppointmentDate >= query.From &&
                item.LocalAppointmentDate <= query.To);

        if (query.BranchId is long requestedBranchId)
        {
            appointments = appointments.Where(item => item.BranchId == requestedBranchId);
        }
        if (normalizedStatus is not null)
        {
            appointments = appointments.Where(item => item.Status == normalizedStatus);
        }
        if (query.EmployeeId is long employeeId)
        {
            appointments = appointments.Where(item => item.Services.Any(service =>
                service.DeletedAtUtc == null &&
                service.Employees.Any(employee =>
                    employee.EmployeeId == employeeId &&
                    employee.DeletedAtUtc == null)));
        }
        if (query.CustomerId is long customerId)
        {
            appointments = appointments.Where(item => item.CustomerId == customerId);
        }
        if (normalizedSource is not null)
        {
            appointments = appointments.Where(item => item.Source == normalizedSource);
        }
        if (normalizedSearch is not null)
        {
            appointments = appointments.Where(item =>
                item.AppointmentNumber.Contains(normalizedSearch) ||
                (item.GuestName != null && item.GuestName.Contains(normalizedSearch)) ||
                (item.GuestMobileNormalized != null && item.GuestMobileNormalized.Contains(normalizedSearch)) ||
                (item.Customer != null &&
                 (item.Customer.Code.Contains(normalizedSearch) ||
                  item.Customer.FullName.Contains(normalizedSearch) ||
                  item.Customer.MobileNormalized.Contains(normalizedSearch))));
        }

        var totalCount = await appointments.CountAsync(cancellationToken);
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)query.PageSize);
        var items = await appointments
            .OrderBy(item => item.LocalAppointmentDate)
            .ThenBy(item => item.LocalStartTimeSnapshot)
            .ThenBy(item => item.AppointmentNumber)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return new AppointmentPageResult(
            items.Select(MapSummary).ToArray(),
            query.Page,
            query.PageSize,
            totalCount,
            totalPages);
    }

    public async Task<AppointmentDetailsResult> GetAppointmentAsync(
        long id,
        CancellationToken cancellationToken = default)
    {
        var scope = _accessService.GetScope();
        var access = await _accessService.GetAccessAsync(scope, cancellationToken);
        var appointment = await GetAppointmentEntityAsync(
            scope.SalonId,
            id,
            asTracking: false,
            cancellationToken);
        AppointmentAccessService.EnsureReadable(access, appointment.BranchId);
        return MapDetails(appointment);
    }
}

using Salon.Application.Features.Pos;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosSalePricingService
{
    private static List<PricedPosEmployee> MapAppointmentEmployees(
        AppointmentService service) =>
        service.Employees
            .OrderByDescending(item => item.IsPrimary)
            .ThenBy(item => item.Employee.Code)
            .Select(item => new PricedPosEmployee(
                item.EmployeeId,
                item.Employee.Code,
                item.Employee.NameEnglish,
                item.IsPrimary,
                item.ContributionMethod,
                item.ContributionValue))
            .ToList();

    private static List<PricedPosEmployee> MapRequestedEmployees(
        PosSaleLineInput input,
        IReadOnlyDictionary<long, EmployeeProfile> employees,
        IReadOnlySet<long> assignedEmployeeIds,
        IReadOnlySet<(long EmployeeId, long ServiceId)> activeSkillKeys,
        long serviceId,
        int lineIndex)
    {
        var requested = input.Employees?.ToArray() ?? [];
        if (requested.Length == 0)
            return [];

        // Appointment booking eligibility does not prevent regular POS service work.
        if (requested.Any(item =>
                !employees.ContainsKey(item.EmployeeId) ||
                !assignedEmployeeIds.Contains(item.EmployeeId) ||
                !activeSkillKeys.Contains((item.EmployeeId, serviceId))))
        {
            throw new PosNotFoundException(
                "A selected POS employee is inactive, unassigned, or lacks this service skill.");
        }

        var usesPercentages = requested.Any(item => item.ContributionPercentage.HasValue);
        return requested.Select(item =>
        {
            var employee = employees[item.EmployeeId];
            return new PricedPosEmployee(
                employee.Id,
                employee.Code,
                employee.NameEnglish,
                item.IsPrimary,
                usesPercentages
                    ? AppointmentContributionMethods.Percentage
                    : requested.Length == 1
                        ? AppointmentContributionMethods.Individual
                        : AppointmentContributionMethods.RoleBased,
                item.ContributionPercentage);
        }).ToList();
    }
}

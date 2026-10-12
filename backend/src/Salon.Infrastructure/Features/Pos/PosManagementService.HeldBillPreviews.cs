using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Salon.Application.Features.Pos;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Features.Pos;

internal sealed partial class PosManagementService
{
    private async Task<Dictionary<long, IReadOnlyCollection<PosHeldBillServicePreviewResult>>> BuildHeldBillPreviewsAsync(
        long salonId,
        long branchId,
        IReadOnlyCollection<PosHeldBill> heldBills,
        CancellationToken cancellationToken)
    {
        var savedLines = heldBills.ToDictionary(bill => bill.Id, ReadServiceLines);
        var employeeIds = savedLines.Values.SelectMany(lines => lines)
            .Where(line => line.EmployeeId.HasValue)
            .Select(line => line.EmployeeId!.Value)
            .Distinct().ToArray();
        var employees = employeeIds.Length == 0
            ? []
            : await _dbContext.Employees.AsNoTracking()
                .Where(employee => employee.SalonId == salonId && employee.IsActive &&
                    employee.DeletedAtUtc == null && employeeIds.Contains(employee.Id) &&
                    employee.BranchAssignments.Any(assignment => assignment.BranchId == branchId &&
                        assignment.IsActive && assignment.DeletedAtUtc == null))
                .Select(employee => new { employee.Id, employee.NameEnglish, employee.NameArabic })
                .ToArrayAsync(cancellationToken);
        var names = employees.ToDictionary(employee => employee.Id);

        return savedLines.ToDictionary(pair => pair.Key,
            pair => (IReadOnlyCollection<PosHeldBillServicePreviewResult>)pair.Value.Select(line =>
            {
                var employee = line.EmployeeId.HasValue ? names.GetValueOrDefault(line.EmployeeId.Value) : null;
                return new PosHeldBillServicePreviewResult(
                    line.NameEnglish,
                    line.NameArabic,
                    line.EmployeeId.HasValue,
                    employee?.NameEnglish,
                    employee?.NameArabic);
            }).ToArray());
    }

    private static List<HeldServiceLine> ReadServiceLines(PosHeldBill bill)
    {
        try
        {
            using var draft = JsonDocument.Parse(bill.DraftJson);
            if (!draft.RootElement.TryGetProperty("lines", out var lines) || lines.ValueKind != JsonValueKind.Array)
                return [];

            using var context = string.IsNullOrWhiteSpace(bill.ContextJson)
                ? null
                : JsonDocument.Parse(bill.ContextJson);
            var assignments = context?.RootElement.TryGetProperty("lineEmployeeIds", out var value) == true &&
                value.ValueKind == JsonValueKind.Object ? value : default;

            var result = new List<HeldServiceLine>();
            foreach (var line in lines.EnumerateArray())
            {
                if (line.ValueKind != JsonValueKind.Object ||
                    !line.TryGetProperty("type", out var type) || type.ValueKind != JsonValueKind.String ||
                    type.GetString() != "SERVICE" ||
                    !line.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.Number ||
                    !id.TryGetInt64(out var serviceId) || serviceId <= 0)
                    continue;

                long? employeeId = null;
                if (assignments.ValueKind == JsonValueKind.Object &&
                    assignments.TryGetProperty($"SERVICE:{serviceId}", out var assigned) &&
                    assigned.ValueKind == JsonValueKind.Number &&
                    assigned.TryGetInt64(out var parsedId) && parsedId > 0)
                    employeeId = parsedId;

                result.Add(new HeldServiceLine(
                    line.TryGetProperty("nameEnglish", out var english) && english.ValueKind == JsonValueKind.String
                        ? english.GetString() ?? "" : "",
                    line.TryGetProperty("nameArabic", out var arabic) && arabic.ValueKind == JsonValueKind.String
                        ? arabic.GetString() ?? "" : "",
                    employeeId));
            }
            return result;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private sealed record HeldServiceLine(string NameEnglish, string NameArabic, long? EmployeeId);
}

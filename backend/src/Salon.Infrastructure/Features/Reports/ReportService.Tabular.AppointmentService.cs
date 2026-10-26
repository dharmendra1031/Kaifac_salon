using Salon.Application.Abstractions;
using Salon.Application.Features.Reports;
using Salon.Domain.Entities;
using Salon.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Salon.Infrastructure.Features.Reports;

public sealed partial class ReportService
{
    private async Task<TabularCaseResult?> GetTabularAppointmentServiceAsync(TabularReportContext context)
    {
        var reportKey = context.ReportKey;
        var from = context.From;
        var to = context.To;
        var asOfUtc = context.AsOfUtc;
        var page = context.Page;
        var pageSize = context.PageSize;
        var token = context.Token;
        var branchFilterId = context.BranchFilterId;
        var filters = context.Filters;
        var branch = context.Branch;
        var skip = context.Skip;
        var hasActiveSalesFilters = context.HasActiveSalesFilters;
        var matchingSalesInvoiceIds = context.MatchingSalesInvoiceIds;
        var serviceFilterId = context.ServiceFilterId;
        var matchingServiceLineIds = MatchingServiceLineIds(serviceFilterId.GetValueOrDefault());
        var employeeFilterId = context.EmployeeFilterId;
        var productFilterId = context.ProductFilterId;
        var appointments = context.Appointments;
        var resultBranchId = branch.BranchId;
        var resultCurrencyCode = branch.CurrencyCode;
        var resultCurrencyDigits = branch.CurrencyDigits;
        TabularReportRowResult[] rows;
        int totalCount;
        switch (reportKey)
        {
            case "upcoming-appointment-report":
                {
                    var upcoming = appointments.Where(item =>
                        item.Status == AppointmentStatuses.Booked ||
                        item.Status == AppointmentStatuses.Confirmed);

                    totalCount = await upcoming.CountAsync(token);

                    rows = await upcoming
                        .OrderBy(item => item.LocalAppointmentDate)
                        .ThenBy(item => item.LocalStartTimeSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.AppointmentNumber,
                            item.Customer != null
                                ? item.Customer.FullName
                                : item.GuestName ?? "Guest",
                            item.LocalAppointmentDate.ToString("dd/MM/yyyy") +
                                " · " + item.LocalStartTimeSnapshot.ToString("HH:mm") +
                                " · " + item.Status,
                            item.Services.Count(service =>
                                service.DeletedAtUtc == null),
                            0m,
                            0m))
                        .ToArrayAsync(token);

                    break;
                }

            case "completed-appointment-report":
            case "cancelled-appointment-report":
            case "no-show-report":
                {
                    var requiredStatus = reportKey switch
                    {
                        "completed-appointment-report" => AppointmentStatuses.Completed,
                        "cancelled-appointment-report" => AppointmentStatuses.Cancelled,
                        _ => AppointmentStatuses.NoShow
                    };

                    var statusAppointments = appointments
                        .Where(item => item.Status == requiredStatus);

                    totalCount = await statusAppointments.CountAsync(token);

                    rows = await statusAppointments
                        .OrderByDescending(item => item.LocalAppointmentDate)
                        .ThenBy(item => item.LocalStartTimeSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.AppointmentNumber,
                            item.Customer != null
                                ? item.Customer.FullName
                                : item.GuestName ?? "Guest",
                            item.LocalAppointmentDate.ToString("dd/MM/yyyy") +
                                " · " + item.LocalStartTimeSnapshot.ToString("HH:mm") +
                                " · " +
                                (item.CancellationReason ??
                                    item.NoShowReason ??
                                    item.Status),
                            item.Services.Count(service =>
                                service.DeletedAtUtc == null),
                            0m,
                            0m))
                        .ToArrayAsync(token);

                    break;
                }

            case "rescheduled-appointment-report":
                {
                    var auditFromUtc = DateTime.SpecifyKind(
                        from.ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);
                    var auditToUtc = DateTime.SpecifyKind(
                        to.AddDays(1).ToDateTime(TimeOnly.MinValue),
                        DateTimeKind.Utc);

                    var rescheduleQuery = _dbContext.AuditLogs
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.BranchId == branch.BranchId &&
                            item.Action == "APPOINTMENT_RESCHEDULED" &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.CreatedAtUtc >= auditFromUtc &&
                            item.CreatedAtUtc < auditToUtc);

                    totalCount = await rescheduleQuery.CountAsync(token);

                    var reschedulePage = await rescheduleQuery
                        .OrderByDescending(item => item.CreatedAtUtc)
                        .ThenByDescending(item => item.Id)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new
                        {
                            item.Id,
                            item.EntityId,
                            item.CreatedAtUtc,
                            item.MetadataJson
                        })
                        .ToArrayAsync(token);

                    rows = reschedulePage
                        .Select(item => new TabularReportRowResult(
                            item.Id.ToString(),
                            string.IsNullOrWhiteSpace(item.EntityId)
                                ? "Appointment"
                                : $"Appointment #{item.EntityId}",
                            $"{item.CreatedAtUtc:dd/MM/yyyy HH:mm:ss} UTC · Rescheduled",
                            1,
                            0m,
                            0m))
                        .ToArray();

                    break;
                }

            case "staff-wise-appointment":
                {
                    var staffAppointments = _dbContext.AppointmentServiceEmployees
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.DeletedAtUtc == null &&
                            item.AppointmentService.DeletedAtUtc == null &&
                            item.AppointmentService.Appointment.DeletedAtUtc == null &&
                            item.AppointmentService.Appointment.BranchId == branch.BranchId &&
                            item.AppointmentService.Appointment.CreatedAtUtc <= asOfUtc &&
                            item.AppointmentService.Appointment.LocalAppointmentDate >= from &&
                            item.AppointmentService.Appointment.LocalAppointmentDate <= to)
                        .GroupBy(item => new
                        {
                            item.EmployeeId,
                            item.Employee.Code,
                            item.Employee.NameEnglish
                        });

                    totalCount = await staffAppointments.CountAsync(token);

                    rows = await staffAppointments
                        .OrderByDescending(group =>
                            group.Select(item =>
                                item.AppointmentService.AppointmentId)
                                .Distinct()
                                .Count())
                        .ThenBy(group => group.Key.NameEnglish)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.EmployeeId.ToString(),
                            group.Key.NameEnglish,
                            group.Key.Code,
                            group.Select(item =>
                                item.AppointmentService.AppointmentId)
                                .Distinct()
                                .Count(),
                            group.Count(item =>
                                item.AppointmentService.Appointment.Status ==
                                    AppointmentStatuses.Completed),
                            0m))
                        .ToArrayAsync(token);

                    break;
                }

            case "branch-wise-appointment":
                {
                    var reportBranches = await GetFilteredAuthorizedReportBranchesAsync(
                        branchFilterId,
                        token);
                    var reportBranchIds = reportBranches
                        .Select(item => item.BranchId)
                        .ToArray();

                    SetBranchReportMetadata(
                        reportBranches,
                        branchFilterId,
                        ref resultBranchId,
                        ref resultCurrencyCode,
                        ref resultCurrencyDigits);

                    var branchAppointments = _dbContext.Appointments
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            reportBranchIds.Contains(item.BranchId) &&
                            item.DeletedAtUtc == null &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.LocalAppointmentDate >= from &&
                            item.LocalAppointmentDate <= to)
                        .GroupBy(item => new
                        {
                            item.BranchId,
                            item.Branch.Code,
                            item.Branch.Name
                        });

                    totalCount = await branchAppointments.CountAsync(token);

                    rows = await branchAppointments
                        .OrderByDescending(group => group.Count())
                        .ThenBy(group => group.Key.BranchId)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.BranchId.ToString(),
                            group.Key.Code + " - " + group.Key.Name,
                            "Appointments",
                            group.Count(),
                            group.Count(item =>
                                item.Status == AppointmentStatuses.Completed),
                            group.Count(item =>
                                item.Status == AppointmentStatuses.Cancelled ||
                                item.Status == AppointmentStatuses.NoShow)))
                        .ToArrayAsync(token);

                    break;
                }

            case "service-wise-appointment":
                {
                    var serviceAppointments = _dbContext.AppointmentServices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.DeletedAtUtc == null &&
                            item.Appointment.DeletedAtUtc == null &&
                            item.Appointment.BranchId == branch.BranchId &&
                            item.Appointment.CreatedAtUtc <= asOfUtc &&
                            item.Appointment.LocalAppointmentDate >= from &&
                            item.Appointment.LocalAppointmentDate <= to)
                        .GroupBy(item => new
                        {
                            item.ServiceId,
                            item.ServiceCodeSnapshot,
                            item.ServiceNameEnglishSnapshot
                        });

                    totalCount = await serviceAppointments.CountAsync(token);

                    rows = await serviceAppointments
                        .OrderByDescending(group =>
                            group.Sum(item => item.Quantity))
                        .ThenBy(group => group.Key.ServiceNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.ServiceId.ToString(),
                            group.Key.ServiceNameEnglishSnapshot,
                            group.Key.ServiceCodeSnapshot,
                            group.Sum(item => item.Quantity),
                            group.Sum(item =>
                                item.UnitPriceSnapshot *
                                item.Quantity),
                            group.Count(item =>
                                item.Status == AppointmentServiceStatuses.Completed)))
                        .ToArrayAsync(token);

                    break;
                }

            case "appointment-conversion-report":
                {
                    var convertedAppointmentIds = _dbContext.SalonInvoices
                        .AsNoTracking()
                        .Where(invoice =>
                            invoice.SalonId == branch.SalonId &&
                            invoice.BranchId == branch.BranchId &&
                            invoice.AppointmentId != null &&
                            invoice.Status == InvoiceStatuses.Posted &&
                            invoice.CreatedAtUtc <= asOfUtc)
                        .Select(invoice => invoice.AppointmentId)
                        .Distinct();

                    var conversionQuery =
                        from appointment in appointments
                        join convertedId in convertedAppointmentIds
                            on (long?)appointment.Id equals convertedId into matches
                        from convertedId in matches.DefaultIfEmpty()
                        group convertedId by appointment.LocalAppointmentDate;

                    totalCount = await conversionQuery.CountAsync(token);

                    var conversionPage = await conversionQuery
                        .Select(group => new
                        {
                            Date = group.Key,
                            AppointmentCount = group.Count(),
                            ConvertedCount = group.Count(convertedId => convertedId != null)
                        })
                        .OrderBy(item => item.Date)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = conversionPage
                        .Select(item =>
                        {
                            var rate = item.AppointmentCount == 0
                                ? 0m
                                : decimal.Round(
                                    item.ConvertedCount * 100m /
                                    item.AppointmentCount,
                                    2);

                            return new TabularReportRowResult(
                                item.Date.ToString("dd/MM/yyyy"),
                                item.Date.ToString("dd/MM/yyyy"),
                                "Appointment to posted invoice",
                                item.AppointmentCount,
                                item.ConvertedCount,
                                rate);
                        })
                        .ToArray();

                    break;
                }

            case "peak-hours-report":
                {
                    var peakHourQuery = appointments
                        .GroupBy(item => item.LocalStartTimeSnapshot.Hour);

                    totalCount = await peakHourQuery.CountAsync(token);

                    rows = await peakHourQuery
                        .OrderByDescending(group => group.Count())
                        .ThenBy(group => group.Key)
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.ToString(),
                            group.Key.ToString("00") + ":00",
                            "Appointment start hour",
                            group.Count(),
                            group.Count(item =>
                                item.Status == AppointmentStatuses.Completed),
                            group.Count(item =>
                                item.Status == AppointmentStatuses.NoShow)))
                        .ToArrayAsync(token);

                    break;
                }

            case "appointment-register":
                totalCount = await appointments.CountAsync(token);
                rows = await appointments.OrderBy(item => item.LocalAppointmentDate).ThenBy(item => item.LocalStartTimeSnapshot)
                    .Skip(skip).Take(pageSize).Select(item => new TabularReportRowResult(item.AppointmentNumber,
                        item.Customer != null ? item.Customer.FullName : item.GuestName ?? "Guest", item.Status + " / " + item.Source,
                        item.Services.Count(service => service.DeletedAtUtc == null), 0, 0)).ToArrayAsync(token);
                break;
            case "appointment-status":
                var statusQuery = appointments.GroupBy(item => item.Status);
                totalCount = await statusQuery.CountAsync(token); rows = await statusQuery.OrderByDescending(group => group.Count()).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key, group.Key, "Appointment status", group.Count(), 0, 0)).ToArrayAsync(token); break;
            case "appointment-source":
                var sourceQuery = appointments.GroupBy(item => item.Source);
                totalCount = await sourceQuery.CountAsync(token); rows = await sourceQuery.OrderByDescending(group => group.Count()).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key, group.Key, "Booking source", group.Count(), 0, 0)).ToArrayAsync(token); break;
            case "appointment-cancellations":
                var cancellationQuery = appointments.Where(item => item.Status == AppointmentStatuses.Cancelled || item.Status == AppointmentStatuses.NoShow)
                    .GroupBy(item => new { item.Status, Reason = item.CancellationReason ?? item.NoShowReason ?? "Not specified" });
                totalCount = await cancellationQuery.CountAsync(token); rows = await cancellationQuery.OrderByDescending(group => group.Count()).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.Status + ":" + group.Key.Reason, group.Key.Reason, group.Key.Status, group.Count(), 0, 0)).ToArrayAsync(token); break;
            case "appointment-completion":
                var completionGroups = appointments.GroupBy(item => item.LocalAppointmentDate);
                totalCount = await completionGroups.CountAsync(token);
                var completionPage = await completionGroups.Select(group => new { Date = group.Key, Completed = group.Count(item => item.Status == AppointmentStatuses.Completed), Total = group.Count() }).OrderBy(item => item.Date).Skip(skip).Take(pageSize).ToArrayAsync(token);
                rows = completionPage.Select(item => new TabularReportRowResult(item.Date.ToString("dd/MM/yyyy"), item.Date.ToString("dd/MM/yyyy"), "Completed appointments", item.Completed, item.Total, 0)).ToArray(); break;

            //case "service-performance":
            //    var serviceQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.LineType == InvoiceLineTypes.Service && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
            //        .GroupBy(item => new { item.ItemCodeSnapshot, item.ItemNameEnglishSnapshot });
            //    totalCount = await serviceQuery.CountAsync(token); rows = await serviceQuery.OrderByDescending(group => group.Sum(item => item.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.ItemCodeSnapshot, group.Key.ItemNameEnglishSnapshot, "Service sales", (int)group.Sum(item => item.Quantity), group.Sum(item => item.DiscountedAmount), group.Sum(item => item.TaxAmount))).ToArrayAsync(token); break;

            case "service-performance":
                {
                    var employeeNames =
                        await GetPrimaryEmployeeNamesByServiceAsync(
                            branch,
                            from,
                            to,
                            asOfUtc,
                            token,
                            filters);

                    var serviceQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to).Where(item => (!hasActiveSalesFilters || matchingSalesInvoiceIds.Contains(item.InvoiceId)) && (!serviceFilterId.HasValue || matchingServiceLineIds.Contains(item.Id)) && (!employeeFilterId.HasValue || _dbContext.InvoiceLineEmployees.Any(emp => emp.InvoiceLineId == item.Id && emp.IsPrimary && emp.EmployeeId == employeeFilterId.Value)))
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await serviceQuery.CountAsync(token);

                    var servicePage = await serviceQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            NetSales = group.Sum(item => item.LineTotalAmount),
                            Tax = group.Sum(item => item.TaxAmount)
                        })
                        .OrderByDescending(item => item.NetSales)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = servicePage
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            employeeNames.TryGetValue(
                                item.ItemCodeSnapshot,
                                out var names)
                                ? $"Employee: {names}"
                                : "Employee: Not assigned",
                            (int)item.Quantity,
                            item.NetSales,
                            item.Tax))
                        .ToArray();

                    break;
                }

            case "service-wise-quantity":
                {
                    var employeeNames =
                        await GetPrimaryEmployeeNamesByServiceAsync(
                            branch,
                            from,
                            to,
                            asOfUtc,
                            token);

                    var quantityQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await quantityQuery.CountAsync(token);

                    var quantityPage = await quantityQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Transactions = group.Count(),
                            Quantity = group.Sum(item => item.Quantity),
                            NetSales = group.Sum(item => item.LineTotalAmount)
                        })
                        .OrderByDescending(item => item.Quantity)
                        .ThenByDescending(item => item.NetSales)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = quantityPage
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            employeeNames.TryGetValue(
                                item.ItemCodeSnapshot,
                                out var names)
                                ? $"Employee: {names}"
                                : "Employee: Not assigned",
                            item.Transactions,
                            item.Quantity,
                            item.NetSales))
                        .ToArray();

                    break;
                }

            case "service-wise-revenue":
                {
                    var employeeNames =
                        await GetPrimaryEmployeeNamesByServiceAsync(
                            branch,
                            from,
                            to,
                            asOfUtc,
                            token);

                    var revenueQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await revenueQuery.CountAsync(token);

                    var revenuePage = await revenueQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            Revenue = group.Sum(item => item.LineTotalAmount),
                            Tax = group.Sum(item => item.TaxAmount)
                        })
                        .OrderByDescending(item => item.Revenue)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = revenuePage
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            employeeNames.TryGetValue(
                                item.ItemCodeSnapshot,
                                out var names)
                                ? $"Employee: {names}"
                                : "Employee: Not assigned",
                            (int)item.Quantity,
                            item.Revenue,
                            item.Tax))
                        .ToArray();

                    break;
                }

            case "service-wise-discount":
                {
                    var employeeNames =
                        await GetPrimaryEmployeeNamesByServiceAsync(
                            branch,
                            from,
                            to,
                            asOfUtc,
                            token);

                    var serviceDiscountQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await serviceDiscountQuery.CountAsync(token);

                    var discountPage = await serviceDiscountQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            Discount = group.Sum(item =>
                                item.LineAdjustmentAmount +
                                item.AllocatedInvoiceAdjustmentAmount),
                            NetSales = group.Sum(item => item.LineTotalAmount)
                        })
                        .OrderByDescending(item => item.Discount)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = discountPage
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            employeeNames.TryGetValue(
                                item.ItemCodeSnapshot,
                                out var names)
                                ? $"Employee: {names}"
                                : "Employee: Not assigned",
                            (int)item.Quantity,
                            item.Discount,
                            item.NetSales))
                        .ToArray();

                    break;
                }

            case "service-wise-tax":
                {
                    var employeeNames =
                        await GetPrimaryEmployeeNamesByServiceAsync(
                            branch,
                            from,
                            to,
                            asOfUtc,
                            token);

                    var taxQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await taxQuery.CountAsync(token);

                    var taxPage = await taxQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            Tax = group.Sum(item => item.TaxAmount),
                            Taxable = group.Sum(item => item.TaxableBaseAmount)
                        })
                        .OrderByDescending(item => item.Tax)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = taxPage
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            employeeNames.TryGetValue(
                                item.ItemCodeSnapshot,
                                out var names)
                                ? $"Employee: {names}"
                                : "Employee: Not assigned",
                            (int)item.Quantity,
                            item.Tax,
                            item.Taxable))
                        .ToArray();

                    break;
                }

            case "most-popular-services":
            case "least-popular-services":
                {
                    var popularityQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await popularityQuery.CountAsync(token);

                    var popularityPage = await popularityQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            NetSales = group.Sum(item => item.LineTotalAmount),
                            Tax = group.Sum(item => item.TaxAmount)
                        })
                        .ToArrayAsync(token);

                    var ordered = reportKey == "most-popular-services"
                        ? popularityPage
                            .OrderByDescending(item => item.Quantity)
                            .ThenByDescending(item => item.NetSales)
                        : popularityPage
                            .OrderBy(item => item.Quantity)
                            .ThenBy(item => item.NetSales);

                    rows = ordered
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(item => new TabularReportRowResult(
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot,
                            "Service popularity by sold quantity",
                            (int)item.Quantity,
                            item.NetSales,
                            item.Tax))
                        .ToArray();

                    break;
                }

            case "average-service-value":
                {
                    var averageServiceQuery = _dbContext.InvoiceLines
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.CreatedAtUtc <= asOfUtc &&
                            item.Invoice.BranchId == branch.BranchId &&
                            item.Invoice.Status == InvoiceStatuses.Posted &&
                            item.LineType == InvoiceLineTypes.Service &&
                            item.Invoice.LocalBusinessDate >= from &&
                            item.Invoice.LocalBusinessDate <= to)
                        .GroupBy(item => new
                        {
                            item.ItemCodeSnapshot,
                            item.ItemNameEnglishSnapshot
                        });

                    totalCount = await averageServiceQuery.CountAsync(token);

                    var averageServicePage = await averageServiceQuery
                        .Select(group => new
                        {
                            group.Key.ItemCodeSnapshot,
                            group.Key.ItemNameEnglishSnapshot,
                            Quantity = group.Sum(item => item.Quantity),
                            NetSales = group.Sum(item => item.LineTotalAmount)
                        })
                        .OrderByDescending(item =>
                            item.Quantity == 0m
                                ? 0m
                                : item.NetSales / item.Quantity)
                        .ThenBy(item => item.ItemNameEnglishSnapshot)
                        .Skip(skip)
                        .Take(pageSize)
                        .ToArrayAsync(token);

                    rows = averageServicePage
                        .Select(item =>
                        {
                            var averageValue = item.Quantity == 0m
                                ? 0m
                                : item.NetSales / item.Quantity;

                            return new TabularReportRowResult(
                                item.ItemCodeSnapshot,
                                item.ItemNameEnglishSnapshot,
                                "Average service value",
                                (int)item.Quantity,
                                averageValue,
                                item.NetSales);
                        })
                        .ToArray();

                    break;
                }

            case "service-usage-booking-trend":
                {
                    var serviceTrendQuery = _dbContext.AppointmentServices
                        .AsNoTracking()
                        .Where(item =>
                            item.SalonId == branch.SalonId &&
                            item.DeletedAtUtc == null &&
                            item.Appointment.DeletedAtUtc == null &&
                            item.Appointment.BranchId == branch.BranchId &&
                            item.Appointment.CreatedAtUtc <= asOfUtc &&
                            item.Appointment.LocalAppointmentDate >= from &&
                            item.Appointment.LocalAppointmentDate <= to)
                        .GroupBy(item => new
                        {
                            item.Appointment.LocalAppointmentDate,
                            item.ServiceCodeSnapshot,
                            item.ServiceNameEnglishSnapshot
                        });

                    totalCount = await serviceTrendQuery.CountAsync(token);

                    rows = await serviceTrendQuery
                        .OrderBy(group => group.Key.LocalAppointmentDate)
                        .ThenByDescending(group => group.Sum(item => item.Quantity))
                        .Skip(skip)
                        .Take(pageSize)
                        .Select(group => new TabularReportRowResult(
                            group.Key.LocalAppointmentDate.ToString("dd/MM/yyyy") +
                                ":" + group.Key.ServiceCodeSnapshot,
                            group.Key.ServiceNameEnglishSnapshot,
                            group.Key.LocalAppointmentDate.ToString("dd/MM/yyyy") +
                                " · " + group.Key.ServiceCodeSnapshot,
                            group.Sum(item => item.Quantity),
                            group.Sum(item =>
                                item.UnitPriceSnapshot *
                                item.Quantity),
                            group.Count(item =>
                                item.Status ==
                                    AppointmentServiceStatuses.Completed)))
                        .ToArrayAsync(token);

                    break;
                }

            case "service-category-performance":
                var categoryQuery = _dbContext.InvoiceLines.AsNoTracking().Where(item => item.SalonId == branch.SalonId && item.CreatedAtUtc <= asOfUtc && item.Invoice.CreatedAtUtc <= asOfUtc && item.Invoice.BranchId == branch.BranchId && item.Invoice.Status == InvoiceStatuses.Posted && item.ServiceId != null && item.Invoice.LocalBusinessDate >= from && item.Invoice.LocalBusinessDate <= to)
                    .GroupBy(item => new { item.Service!.Category.Code, item.Service.Category.NameEnglish });
                totalCount = await categoryQuery.CountAsync(token); rows = await categoryQuery.OrderByDescending(group => group.Sum(item => item.DiscountedAmount)).Skip(skip).Take(pageSize).Select(group => new TabularReportRowResult(group.Key.Code, group.Key.NameEnglish, "Service category", group.Count(), group.Sum(item => item.DiscountedAmount), group.Sum(item => item.TaxAmount))).ToArrayAsync(token); break;
            default: return null;
        }
        return new TabularCaseResult(resultBranchId, resultCurrencyCode, resultCurrencyDigits, totalCount, rows);
    }
}

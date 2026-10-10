using Microsoft.EntityFrameworkCore;
using Salon.Domain.Entities;

namespace Salon.Infrastructure.Persistence.Seeding;

public sealed partial class KuwaitOperationalDemoSeeder
{
    private async Task VerifyCompleteSeedAsync(
        long salonId,
        int branchCount,
        CancellationToken token)
    {
        var counts = new
        {
            Branches = await _db.Branches.CountAsync(
                item => item.SalonId == salonId && item.IsActive && item.DeletedAtUtc == null,
                token),
            Services = await _db.Services.CountAsync(
                item => item.SalonId == salonId && item.IsActive && item.DeletedAtUtc == null,
                token),
            Customers = await _db.Customers.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-C"),
                token),
            Employees = await _db.Employees.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-E"),
                token),
            Products = await _db.Products.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-"),
                token),
            Appointments = await _db.Appointments.CountAsync(
                item => item.SalonId == salonId && item.AppointmentNumber.StartsWith("DEMO-A"),
                token),
            Offers = await _db.CustomerOffers.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-"),
                token),
            MembershipPlans = await _db.MembershipPlans.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-"),
                token),
            MembershipSubscriptions = await _db.MembershipSubscriptions.CountAsync(
                item => item.SalonId == salonId,
                token),
            LoyaltyAccounts = await _db.LoyaltyAccounts.CountAsync(
                item => item.SalonId == salonId,
                token),
            Packages = await _db.ServicePackages.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-"),
                token),
            Suppliers = await _db.Suppliers.CountAsync(
                item => item.SalonId == salonId && item.Code.StartsWith("DEMO-SUP-"),
                token),
            PurchaseOrders = await _db.PurchaseOrders.CountAsync(
                item => item.SalonId == salonId &&
                        item.PurchaseOrderNumber != null &&
                        item.PurchaseOrderNumber.StartsWith("DEMO-PO-"),
                token),
            StockTransactions = await _db.StockTransactions.CountAsync(
                item => item.SalonId == salonId &&
                        item.IdempotencyKey != null &&
                        item.IdempotencyKey.StartsWith("DEMO-"),
                token),
            Shifts = await _db.EmployeeShifts.CountAsync(
                item => item.SalonId == salonId &&
                        item.Employee.Code.StartsWith("DEMO-E") &&
                        item.IsActive &&
                        item.DeletedAtUtc == null,
                token),
            Attendance = await _db.AttendanceRecords.CountAsync(
                item => item.SalonId == salonId && item.Notes == "Generated demo attendance",
                token),
            Invoices = await _db.SalonInvoices.CountAsync(
                item => item.SalonId == salonId &&
                        item.InvoiceNumber != null &&
                        item.InvoiceNumber.StartsWith("DEMO-INV-"),
                token),
            Payments = await _db.InvoicePayments.CountAsync(
                item => item.SalonId == salonId &&
                        item.PaymentNumber.StartsWith("DEMO-PAY-"),
                token),
            Commissions = await _db.EmployeeCommissions.CountAsync(
                item => item.SalonId == salonId && item.Reason == "Generated demo commission",
                token),
            CashRegisters = await _db.CashRegisterSessions.CountAsync(
                item => item.SalonId == salonId &&
                        item.Status == CashRegisterStatuses.Closed,
                token),
            Payroll = await _db.PayrollPeriods.CountAsync(
                item => item.SalonId == salonId && item.PeriodNumber.StartsWith("DEMO-PAYROLL-"),
                token)
        };

        var errors = new List<string>();
        if (counts.Branches < Math.Max(2, branchCount)) errors.Add($"branches={counts.Branches}");
        if (counts.Services < 21) errors.Add($"services={counts.Services}");
        if (counts.Customers < 60) errors.Add($"customers={counts.Customers}");
        if (counts.Employees < 8) errors.Add($"employees={counts.Employees}");
        if (counts.Products < 12) errors.Add($"products={counts.Products}");
        if (counts.Appointments < 42) errors.Add($"appointments={counts.Appointments}");
        if (counts.Offers < 2) errors.Add($"offers={counts.Offers}");
        if (counts.MembershipPlans < 2) errors.Add($"membershipPlans={counts.MembershipPlans}");
        if (counts.MembershipSubscriptions < 12) errors.Add($"membershipSubscriptions={counts.MembershipSubscriptions}");
        if (counts.LoyaltyAccounts < 30) errors.Add($"loyaltyAccounts={counts.LoyaltyAccounts}");
        if (counts.Packages < 2) errors.Add($"packages={counts.Packages}");
        if (counts.Suppliers < 2) errors.Add($"suppliers={counts.Suppliers}");
        if (counts.PurchaseOrders < branchCount * 2) errors.Add($"purchaseOrders={counts.PurchaseOrders}");
        if (counts.StockTransactions < branchCount) errors.Add($"stockTransactions={counts.StockTransactions}");
        if (counts.Shifts < 40) errors.Add($"shifts={counts.Shifts}");
        if (counts.Attendance < 40) errors.Add($"attendance={counts.Attendance}");
        if (counts.Invoices < 90) errors.Add($"invoices={counts.Invoices}");
        if (counts.Payments < 90) errors.Add($"payments={counts.Payments}");
        if (counts.Commissions < 70) errors.Add($"commissions={counts.Commissions}");
        if (counts.CashRegisters < 1) errors.Add($"cashRegisters={counts.CashRegisters}");
        if (counts.Payroll < 1) errors.Add($"payroll={counts.Payroll}");

        if (errors.Count > 0)
        {
            throw new InvalidOperationException(
                $"Complete Kuwait demo seed verification failed: {string.Join(", ", errors)}.");
        }
    }

}

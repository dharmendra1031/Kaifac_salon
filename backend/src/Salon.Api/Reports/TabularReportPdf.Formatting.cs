using System.Globalization;
using Salon.Application.Features.Reports;

namespace Salon.Api.Reports;

public static partial class TabularReportPdf
{
    private static string CreatePdfDeviceInfo(
        int rowCount)
    {
        _ = rowCount;

        return
            "<DeviceInfo>" +
            "<PageWidth>8.27in</PageWidth>" +
            "<PageHeight>11.69in</PageHeight>" +
            "<MarginTop>0.24in</MarginTop>" +
            "<MarginBottom>0.24in</MarginBottom>" +
            "<MarginLeft>0.24in</MarginLeft>" +
            "<MarginRight>0.24in</MarginRight>" +
            "</DeviceInfo>";
    }

    private static string GetBranchDisplay(
        TabularReportResult report,
        bool isArabic)
    {
        if (!string.IsNullOrWhiteSpace(report.BranchDisplay))
        {
            return isArabic &&
                string.Equals(
                    report.BranchDisplay,
                    "All Branches",
                    StringComparison.OrdinalIgnoreCase)
                ? "جميع الفروع"
                : report.BranchDisplay;
        }

        return report.BranchId > 0
            ? report.BranchId.ToString(CultureInfo.InvariantCulture)
            : isArabic
                ? "جميع الفروع"
                : "All Branches";
    }

    private static string GetLocalizedTitle(
        string reportKey,
        string fallbackTitle,
        bool isArabic)
    {
        if (!isArabic)
        {
            return fallbackTitle;
        }

        return reportKey switch
        {
            "daily-sales" => "تقرير المبيعات اليومية",
            "sales-summary" => "تقرير المبيعات حسب التاريخ",
            "invoice-wise-sales" => "تقرير المبيعات حسب الفاتورة",
            "service-performance" => "تقرير المبيعات حسب الخدمة",
            "staff-wise-sales" => "تقرير المبيعات حسب الموظف",
            "customer-wise-sales" => "تقرير المبيعات حسب العميل",
            "branch-wise-payment-method" => "طريقة الدفع حسب الفرع",
            "branch-sales-comparison" or "branch-performance" => "مقارنة مبيعات الفروع",
            "branch-collection-report" or "branch-wise-collection" => "تقرير تحصيل الفروع",
            "service-wise-discount" => "الخصم حسب الخدمة",
            "branch-wise-service-performance" or "branch-service-performance" => "أداء الخدمات حسب الفرع",
            "slow-moving-products" => "المنتجات بطيئة الحركة",
            "payment-collection-report" => "تقرير تحصيل المدفوعات",
            "cash-collection" => "التحصيل النقدي",
            "knet-collection" => "تحصيل كي نت",
            "card-collection" => "تحصيل بطاقات الائتمان / الخصم",
            "online-payment-collection" => "تحصيل المدفوعات الإلكترونية",
            "payment-method-summary" => "ملخص طرق الدفع",
            "cashier-wise-collection" => "التحصيل حسب الكاشير",
            "service-wise-quantity" => "كمية الخدمات حسب الخدمة",
            "service-wise-revenue" => "إيراد الخدمات حسب الخدمة",
            "service-wise-tax" => "ضريبة الخدمات حسب الخدمة",
            "staff-wise-service-performance" => "أداء الخدمات حسب الموظف",
            "top-selling-products-report" => "المنتجات الأكثر مبيعاً",
            "wamd-payment-collection" => "تحصيل WAMD",
            "staff-incentive-report" => "تقرير حوافز الموظفين",
            "staff-target-vs-achievement" => "هدف الموظف مقابل الإنجاز",
            "customer-birthday-report" => "تقرير أعياد ميلاد العملاء",
            "staff-wise-collection" => "التحصيل حسب الموظف",
            "cancelled-invoice-report" => "تقرير الفواتير الملغاة",
            "discount-report" => "تقرير الخصومات",
            "refund-return-report" => "تقرير الاسترداد / المرتجعات",
            "void-invoice-report" => "تقرير الفواتير المبطلّة",
            "tax-vat-sales-report" => "تقرير ضريبة / ضريبة القيمة المضافة للمبيعات",
            "net-sales-vs-gross-sales" => "صافي المبيعات مقابل إجمالي المبيعات",
            "product-wise-sales" => "تقرير المبيعات حسب المنتج",
            _ => fallbackTitle
        };
    }

}

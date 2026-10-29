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
            "<MarginLeft>0.39in</MarginLeft>" +
            "<MarginRight>0.39in</MarginRight>" +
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
            "branch-wise-profitability" => "هامش الربح التقديري حسب الفرع",
            "sales-target-vs-achievement" => "أهداف مبيعات الموظفين مقابل الإنجاز",
            "expense-summary" => "ملخص التكاليف المباشرة المسجلة",
            "management-kpi-report" => "مؤشرات الأداء الإدارية",
            "daily-sales-summary" => "ملخص المبيعات اليومية",
            "monthly-sales-summary" => "ملخص المبيعات الشهرية",
            "branch-wise-sales-comparison" => "مقارنة المبيعات حسب الفرع",
            "daily-collection-report" => "تقرير التحصيل اليومي",
            "cash-card-knet-online-summary" => "ملخص المدفوعات النقدية والبطاقات وكي نت والإلكترونية",
            "top-performing-staff" => "الموظفون الأعلى أداءً",
            "top-selling-services" => "الخدمات الأكثر مبيعاً",
            "top-selling-products" => "المنتجات الأكثر مبيعاً",
            "outstanding-receivable-summary" => "ملخص المبالغ المستحقة",
            "branch-product-sales" => "مبيعات المنتجات حسب الفرع",
            "branch-customer-count" => "عدد العملاء حسب الفرع",
            "branch-staff-performance" => "أداء الموظفين حسب الفرع",
            "branch-inventory" => "مخزون الفرع",
            "branch-stock-movement" => "حركة مخزون الفرع",
            "branch-stock-valuation" => "تقييم مخزون الفرع",
            "branch-wise-discount" => "الخصومات حسب الفرع",
            "staff-sales-report" => "تقرير مبيعات الموظفين",
            "staff-wise-service-sales" => "مبيعات الخدمات حسب الموظف",
            "staff-wise-product-sales" => "مبيعات المنتجات حسب الموظف",
            "staff-commission-report" => "تقرير عمولات الموظفين",
            "staff-attendance-report" => "تقرير حضور الموظفين",
            "staff-working-hours" => "ساعات عمل الموظفين",
            "staff-performance-ranking" => "ترتيب أداء الموظفين",
            "staff-customer-count" => "عدد العملاء حسب الموظف",
            "staff-average-bill-value" => "متوسط قيمة الفاتورة حسب الموظف",
            "staff-discount-given" => "الخصومات الممنوحة حسب الموظف",
            "staff-refund-cancel-transactions" => "الاسترجاع والإلغاء حسب الموظف",
            "staff-wise-daily-collection" => "التحصيل اليومي حسب الموظف",
            "customer-master-report" => "التقرير الرئيسي للعملاء",
            "new-customers" => "تقرير العملاء الجدد",
            "existing-customer-report" => "تقرير العملاء الحاليين",
            "customer-visit-history" => "سجل زيارات العملاء",
            "customer-wise-sales-report" => "المبيعات حسب العميل",
            "customer-wise-service-history" => "سجل الخدمات حسب العميل",
            "customer-wise-product-purchase" => "مشتريات المنتجات حسب العميل",
            "customer-loyalty-points" => "نقاط ولاء العملاء",
            "customer-membership-status" => "حالة عضوية العملاء",
            "customer-membership-expiry" => "انتهاء عضوية العملاء",
            "customer-outstanding" => "المبالغ المستحقة على العملاء",
            "customer-frequency-report" => "تقرير تكرار زيارات العملاء",
            "customer-lifetime-value" => "القيمة الإجمالية للعميل",
            "current-stock-report" => "تقرير المخزون الحالي",
            "branch-wise-stock" => "المخزون حسب الفرع",
            "stock-valuation-report" => "تقييم المخزون",
            "stock-movement-report" => "حركة المخزون",
            "stock-in-report" => "تقرير إدخال المخزون",
            "stock-out-report" => "تقرير إخراج المخزون",
            "stock-transfer-report" => "تقرير نقل المخزون",
            "stock-adjustment-report" => "تقرير تسويات المخزون",
            "purchase-receipt-report" => "تقرير استلام المشتريات",
            "purchase-return-report-inventory" => "تقرير مرتجعات المشتريات",
            "low-stock-report" => "تقرير انخفاض المخزون",
            "out-of-stock-report" => "تقرير نفاد المخزون",
            "product-consumption-report" => "تقرير استهلاك المنتجات",
            "wastage-report" => "تقرير الهدر",
            "stock-ledger" => "دفتر حركة المخزون",
            "purchase-register" => "سجل المشتريات",
            "purchase-invoice-report" => "تقرير فواتير المشتريات",
            "supplier-wise-purchase" => "المشتريات حسب المورد",
            "branch-wise-purchase" => "المشتريات حسب الفرع",
            "product-wise-purchase" => "المشتريات حسب المنتج",
            "purchase-return" => "مرتجعات المشتريات",
            "purchase-cost-report" => "تقرير تكاليف المشتريات",
            "purchase-tax-report" => "تقرير ضريبة المشتريات",
            "purchase-summary" => "ملخص المشتريات",
            "daily-closing-report" => "تقرير الإغلاق اليومي",
            "cash-short-excess-report" => "تقرير عجز أو زيادة النقد",
            "refund-report" => "تقرير المبالغ المستردة",
            "outstanding-collection-report" => "تقرير تحصيل المبالغ المستحقة",
            "active-membership" => "العضويات النشطة",
            "expired-membership" => "العضويات المنتهية",
            "membership-sold" => "العضويات المباعة",
            "membership-renewal" => "تجديد العضوية",
            "membership-utilization" => "استخدام العضوية",
            "membership-balance" => "رصيد العضوية",
            "membership-revenue" => "إيرادات العضوية",
            "customer-wise-membership" => "العضويات حسب العميل",
            "branch-wise-membership" => "العضويات حسب الفرع",
            "membership-expiry-upcoming" => "العضويات التي ستنتهي قريباً",
            "unused-membership-report" => "تقرير العضويات غير المستخدمة",
            "membership-discount-report" => "تقرير خصومات العضوية",
            "package-sales" => "مبيعات الباقات",
            "active-packages" => "الباقات النشطة",
            "expired-packages" => "الباقات المنتهية",
            "package-utilization" => "استخدام الباقات",
            "package-balance" => "رصيد الباقة",
            "package-wise-revenue" => "الإيرادات حسب الباقة",
            "customer-wise-package" => "الباقات حسب العميل",
            "branch-wise-package" => "الباقات حسب الفرع",
            "package-expiry-report" => "تقرير انتهاء الباقات",
            "package-redemption-report" => "تقرير استخدام الباقات",
            "receivable-report" => "تقرير المبالغ المستحقة",
            "tax-vat-summary" => "ملخص الضريبة وضريبة القيمة المضافة",
            "user-login-history" => "سجل دخول المستخدمين",
            "user-activity-log" => "سجل نشاط المستخدمين",
            "user-wise-activity" => "النشاط حسب المستخدم",
            "daily-appointment-report" => "تقرير المواعيد اليومية",
            "upcoming-appointment-report" => "تقرير المواعيد القادمة",
            "completed-appointment-report" => "تقرير المواعيد المكتملة",
            "cancelled-appointment-report" => "تقرير المواعيد الملغاة",
            "no-show-report" => "تقرير عدم الحضور",
            "rescheduled-appointment-report" => "تقرير المواعيد المعاد جدولتها",
            "staff-wise-appointment" => "المواعيد حسب الموظف",
            "branch-wise-appointment" => "المواعيد حسب الفرع",
            "service-wise-appointment" => "المواعيد حسب الخدمة",
            "appointment-conversion-report" => "تقرير تحويل المواعيد إلى مبيعات",
            "online-vs-walk-in-appointment" => "المواعيد الإلكترونية مقابل الزيارة المباشرة",
            "peak-hours-report" => "تقرير ساعات الذروة",
            "service-sales-report" => "تقرير مبيعات الخدمات",
            "most-popular-services" => "الخدمات الأكثر طلباً",
            "least-popular-services" => "الخدمات الأقل طلباً",
            "service-category-wise-sales" => "مبيعات الخدمات حسب الفئة",
            "average-service-value" => "متوسط قيمة الخدمة",
            "service-usage-booking-trend" => "اتجاه استخدام وحجز الخدمات",
            "product-sales-report" => "تقرير مبيعات المنتجات",
            "product-sales" => "المبيعات حسب المنتج",
            "brand-wise-sales" => "المبيعات حسب العلامة التجارية",
            "staff-wise-product-sales-retail" => "مبيعات المنتجات حسب الموظف",
            "branch-wise-product-sales" => "مبيعات المنتجات حسب الفرع",
            "product-profitability" => "ربحية المنتجات",
            "product-discount-report" => "تقرير خصومات المنتجات",
            "product-return-report" => "تقرير مرتجعات المنتجات",
            "product-tax-report" => "تقرير ضريبة المنتجات",
            "daily-sales" => "تقرير المبيعات اليومية",
            "sales-summary" => "تقرير المبيعات حسب التاريخ",
            "invoice-wise-sales" => "تقرير المبيعات حسب الفاتورة",
            "service-performance" => "تقرير المبيعات حسب الخدمة",
            "staff-wise-sales" => "تقرير المبيعات حسب الموظف",
            "customer-wise-sales" => "تقرير المبيعات حسب العميل",
            "branch-wise-payment-method" => "طريقة الدفع حسب الفرع",
            "branch-sales-comparison" => "مقارنة مبيعات الفروع",
            "branch-performance" => "تقرير المبيعات حسب الفرع",
            "branch-collection-report" => "تقرير تحصيل الفرع",
            "branch-wise-collection" => "التحصيل حسب الفرع",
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
            "service-wise-quantity" => "الكمية حسب الخدمة",
            "service-wise-revenue" => "الإيراد حسب الخدمة",
            "service-wise-tax" => "الضريبة حسب الخدمة",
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
            "net-sales-vs-gross-sales" => "تقرير صافي المبيعات مقابل إجمالي المبيعات",
            "product-wise-sales" => "تقرير المبيعات حسب المنتج",
            _ => fallbackTitle
        };
    }

    private static string GetLocalizedDetail(string detail) =>
        detail switch
        {
            "Refunds" => "المبالغ المستردة",
            "Allocated by primary service share" => "موزع حسب حصة الخدمة الأساسية",
            "Appointment start hour" => "ساعة بدء الموعد",
            "Appointment status" => "حالة الموعد",
            "Appointment to posted invoice" => "المواعيد المحوّلة إلى فواتير مرحلة",
            "Appointments" => "المواعيد",
            "Attendance" => "الحضور",
            "Average service value" => "متوسط قيمة الخدمة",
            "Booking source" => "مصدر الحجز",
            "Commission" => "العمولة",
            "Daily sales" => "المبيعات اليومية",
            "Completed appointments" => "المواعيد المكتملة",
            "Discount source" => "مصدر الخصم",
            "Filtered branch sales" => "مبيعات الفرع حسب عوامل التصفية",
            "Gross vs net sales" => "إجمالي المبيعات مقابل صافي المبيعات",
            "Loyalty transactions" => "حركات الولاء",
            "Membership discount" => "خصم العضوية",
            "Membership purchases" => "مشتريات العضويات",
            "Membership sales" => "مبيعات العضويات",
            "Package purchases" => "مشتريات الباقات",
            "Package redemption" => "استخدام الباقات",
            "Package sales" => "مبيعات الباقات",
            "Payment method" => "طريقة الدفع",
            "Posted product returns" => "مرتجعات المنتجات المرحلة",
            "Posted purchase receipt lines" => "بنود استلام المشتريات المرحلة",
            "Posted purchase receipts" => "إيصالات المشتريات المرحلة",
            "Primary product sales" => "مبيعات المنتجات الأساسية",
            "Primary service sales" => "مبيعات الخدمات الأساسية",
            "Product brand sales" => "مبيعات المنتجات حسب العلامة التجارية",
            "Product discount" => "خصم المنتج",
            "Product sales" => "مبيعات المنتجات",
            "Product tax" => "ضريبة المنتج",
            "Purchase orders" => "أوامر الشراء",
            "Service category" => "فئة الخدمة",
            "Service popularity by sold quantity" => "شعبية الخدمات حسب الكمية المباعة",
            "Service sales" => "مبيعات الخدمات",
            "Succeeded collections" => "التحصيلات الناجحة",
            "Succeeded collections and refunds" => "التحصيلات الناجحة والمبالغ المستردة",
            "Weighted purchase cost" => "متوسط تكلفة الشراء المرجح",
            _ => detail
        };
}

type DashboardTranslation = {
  en: string;
  ar: string;
  hi: string;
};

const dashboardTranslations = {
  'Live branch': { en: 'Live branch', ar: 'الفرع المباشر', hi: 'लाइव ब्रांच' },
  'Add new': { en: 'Add new', ar: 'إضافة جديد', hi: 'नया जोड़ें' },
  'Refreshing...': { en: 'Refreshing...', ar: 'جارٍ التحديث...', hi: 'रिफ्रेश हो रहा है...' },
  'Refresh': { en: 'Refresh', ar: 'تحديث', hi: 'रिफ्रेश' },
  'Current branch': { en: 'Current branch', ar: 'الفرع الحالي', hi: 'वर्तमान ब्रांच' },
  'Dashboard': { en: 'Dashboard', ar: 'لوحة المعلومات', hi: 'डैशबोर्ड' },
  'Some dashboard sections could not be refreshed. Available data is still shown.': {
    en: 'Some dashboard sections could not be refreshed. Available data is still shown.',
    ar: 'تعذر تحديث بعض أقسام لوحة المعلومات. لا تزال البيانات المتاحة معروضة.',
    hi: 'डैशबोर्ड के कुछ सेक्शन रिफ्रेश नहीं हो सके। उपलब्ध डेटा अभी भी दिखाया जा रहा है।',
  },
  'Partial data': { en: 'Partial data', ar: 'بيانات جزئية', hi: 'आंशिक डेटा' },
  'Today at a glance': { en: 'Today at a glance', ar: 'نظرة سريعة على اليوم', hi: 'आज का सारांश' },
  'Today net sales': { en: 'Today net sales', ar: 'صافي مبيعات اليوم', hi: 'आज की शुद्ध बिक्री' },
  'Current branch schedule': { en: 'Current branch schedule', ar: 'جدول الفرع الحالي', hi: 'वर्तमान ब्रांच शेड्यूल' },
  'Today appointments': { en: 'Today appointments', ar: 'مواعيد اليوم', hi: 'आज के अपॉइंटमेंट' },
  'Needs attention now': { en: 'Needs attention now', ar: 'تحتاج إلى الانتباه الآن', hi: 'अभी ध्यान आवश्यक' },
  'In service': { en: 'In service', ar: 'قيد الخدمة', hi: 'सेवा में' },
  'At or below reorder level': { en: 'At or below reorder level', ar: 'عند أو دون مستوى إعادة الطلب', hi: 'रीऑर्डर स्तर पर या उससे नीचे' },
  'Low stock': { en: 'Low stock', ar: 'مخزون منخفض', hi: 'कम स्टॉक' },
  'Full report': { en: 'Full report', ar: 'التقرير الكامل', hi: 'पूरी रिपोर्ट' },
  'Net sales for the last 7 days': { en: 'Net sales for the last 7 days', ar: 'صافي المبيعات لآخر 7 أيام', hi: 'पिछले 7 दिनों की शुद्ध बिक्री' },
  'Sales trend': { en: 'Sales trend', ar: 'اتجاه المبيعات', hi: 'बिक्री रुझान' },
  'View all': { en: 'View all', ar: 'عرض الكل', hi: 'सभी देखें' },
  'Attention & appointments': { en: 'Attention & appointments', ar: 'التنبيهات والمواعيد', hi: 'ध्यान और अपॉइंटमेंट' },
  'Appointment access is not available for this role.': { en: 'Appointment access is not available for this role.', ar: 'الوصول إلى المواعيد غير متاح لهذا الدور.', hi: 'इस भूमिका के लिए अपॉइंटमेंट एक्सेस उपलब्ध नहीं है।' },
  'No appointments scheduled for today.': { en: 'No appointments scheduled for today.', ar: 'لا توجد مواعيد مجدولة لليوم.', hi: 'आज के लिए कोई अपॉइंटमेंट निर्धारित नहीं है।' },
  'Walk-in customer': { en: 'Walk-in customer', ar: 'عميل عابر', hi: 'वॉक-इन ग्राहक' },
  'Unassigned': { en: 'Unassigned', ar: 'غير معيّن', hi: 'असाइन नहीं' },
  '{count} services': { en: '{count} services', ar: '{count} خدمات', hi: '{count} सेवाएँ' },
  'Reporting access is not available for this role.': { en: 'Reporting access is not available for this role.', ar: 'الوصول إلى بيانات التقارير غير متاح لهذا الدور.', hi: 'इस भूमिका के लिए रिपोर्टिंग डेटा एक्सेस उपलब्ध नहीं है।' },
  'No sales recorded in this period.': { en: 'No sales recorded in this period.', ar: 'لم يتم تسجيل مبيعات في هذه الفترة.', hi: 'इस अवधि में कोई बिक्री दर्ज नहीं हुई।' },
  'Total sales (7 days)': { en: 'Total sales (7 days)', ar: 'إجمالي المبيعات (7 أيام)', hi: 'कुल बिक्री (7 दिन)' },
} as const satisfies Record<string, DashboardTranslation>;

export const dashboardArabicTranslations = new Map<string, string>(
  Object.entries(dashboardTranslations).map(([key, value]) => [key, value.ar]),
);

export const dashboardHindiTranslations = new Map<string, string>(
  Object.entries(dashboardTranslations).map(([key, value]) => [key, value.hi]),
);

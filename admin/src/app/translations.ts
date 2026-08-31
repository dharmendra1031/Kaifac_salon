import { translateArabicAdministrationApiMessage } from './arabicAdministrationApiMessages';
import { appointmentArabicTranslations, appointmentHindiTranslations } from './appointmentTranslations';
import { arabicPhase2Translations } from './arabicPhase2Translations';
import { arabicPhase3Translations } from './arabicPhase3Translations';
import { arabicPhase4Translations } from './arabicPhase4Translations';
import { arabicTranslations } from './arabicTranslations';
import { arabicTranslationsRecent } from './arabicTranslationsRecent';
import { arabicTranslationsRuntime } from './arabicTranslationsRuntime';
import { arabicTranslationsSupplement } from './arabicTranslationsSupplement';
import { dashboardArabicTranslations, dashboardHindiTranslations } from './dashboardTranslations';
import { foundationArabicTranslations, foundationHindiTranslations } from './foundationSettingsTranslations';
import { hindiTranslations } from './hindiTranslations';
import { hindiTranslationsRecent } from './hindiTranslationsRecent';
import { reportArabicTranslations, reportHindiTranslations } from './reportTranslations';
import { settingsArabicTranslations, settingsHindiTranslations } from './settingsTranslations';

export type AdminTranslationValues = Record<string, string | number>;
export type AdminTranslationLocale = 'en' | 'ar' | 'hi';

type TranslationSource = ReadonlyMap<string, string>;

const sharedArabicTranslations = new Map<string, string>([
  ['Current branch', 'الفرع الحالي'],
  ['Switching branch', 'جارٍ تبديل الفرع'],
  ['Unable to switch branch.', 'تعذر تبديل الفرع.'],
  ['Branches & Administration', 'الفروع والإدارة'],
  ['Branches, users, access and settings', 'الفروع والمستخدمون والصلاحيات والإعدادات'],
  ['Manage branches, user access and salon-level configuration. Every write is permission checked, branch aware and audited.', 'إدارة الفروع وصلاحيات المستخدمين وإعدادات الصالون. يتم التحقق من كل تعديل وتسجيله حسب الفرع والصلاحيات.'],
  ['Default', 'افتراضي'],
  ['Remove filter', 'إزالة عامل التصفية'],
  ['Form actions', 'إجراءات النموذج'],
  ['Breadcrumb', 'مسار التنقل'],
  ['Image', 'صورة'],
  ['Only JPEG, PNG or WebP images are allowed.', 'يُسمح فقط بصور JPEG أو PNG أو WebP.'],
  ['Image must be 5 MB or smaller.', 'يجب ألا يتجاوز حجم الصورة 5 ميجابايت.'],
  ['Image upload failed.', 'فشل رفع الصورة.'],
  ['Choose {label}', 'اختر {label}'],
  ['JPEG, PNG or WebP - maximum 5 MB', 'JPEG أو PNG أو WebP - الحد الأقصى 5 ميجابايت'],
  ['Uploading...', 'جارٍ الرفع...'],
  ['Change image', 'تغيير الصورة'],
  ['Upload image', 'رفع صورة'],
  ['Remove {label} {index}', 'إزالة {label} {index}'],
  ['Add image ({current}/{maximum})', 'إضافة صورة ({current}/{maximum})'],
  ['Salon Code is required.', 'رمز الصالون مطلوب.'],
  ['Salon Code cannot exceed 50 characters.', 'يجب ألا يتجاوز رمز الصالون 50 حرفاً.'],
  ['Branch Code is required.', 'رمز الفرع مطلوب.'],
  ['Branch Code cannot exceed 50 characters.', 'يجب ألا يتجاوز رمز الفرع 50 حرفاً.'],
  ['Use letters, numbers, hyphens or underscores only.', 'استخدم الأحرف والأرقام والشرطات والشرطات السفلية فقط.'],
  ['Salon name is required.', 'اسم الصالون مطلوب.'],
  ['Salon name cannot exceed 160 characters.', 'يجب ألا يتجاوز اسم الصالون 160 حرفاً.'],
  ['Branch name is required.', 'اسم الفرع مطلوب.'],
  ['Branch name cannot exceed 160 characters.', 'يجب ألا يتجاوز اسم الفرع 160 حرفاً.'],
  ['Owner name is required.', 'اسم المالك مطلوب.'],
  ['Owner name cannot exceed 160 characters.', 'يجب ألا يتجاوز اسم المالك 160 حرفاً.'],
  ['Enter a valid phone number.', 'أدخل رقم هاتف صالحاً.'],
  ['Enter 8 local digits for the selected country.', 'أدخل 8 أرقام محلية للدولة المحددة.'],
  ['Enter 10 local digits for the selected country.', 'أدخل 10 أرقام محلية للدولة المحددة.'],
  ['Enter a valid business email.', 'أدخل بريداً إلكترونياً صالحاً للنشاط.'],
  ['Enter a valid branch email.', 'أدخل بريداً إلكترونياً صالحاً للفرع.'],
  ['Enter a valid owner email.', 'أدخل بريداً إلكترونياً صالحاً للمالك.'],
  ['Select at least one language.', 'اختر لغة واحدة على الأقل.'],
  ['Select only languages supported by the chosen country.', 'اختر فقط اللغات المدعومة للدولة المحددة.'],
  ['The country default language must remain enabled.', 'يجب أن تبقى اللغة الافتراضية للدولة مفعلة.'],
  ['Address line 1 cannot exceed 250 characters.', 'يجب ألا يتجاوز سطر العنوان الأول 250 حرفاً.'],
  ['Address line 2 cannot exceed 250 characters.', 'يجب ألا يتجاوز سطر العنوان الثاني 250 حرفاً.'],
  ['City / locality cannot exceed 120 characters.', 'يجب ألا تتجاوز المدينة أو المنطقة 120 حرفاً.'],
  ['State / governorate cannot exceed 120 characters.', 'يجب ألا تتجاوز الولاية أو المحافظة 120 حرفاً.'],
  ['Postal code cannot exceed 20 characters.', 'يجب ألا يتجاوز الرمز البريدي 20 حرفاً.'],
  ['Owner email or phone is required for login.', 'البريد الإلكتروني أو هاتف المالك مطلوب لتسجيل الدخول.'],
  ['Owner password is required.', 'كلمة مرور المالك مطلوبة.'],
  ['Owner password cannot exceed 128 characters.', 'يجب ألا تتجاوز كلمة مرور المالك 128 حرفاً.'],
  ['Use 10+ characters with uppercase, lowercase, number and special character.', 'استخدم 10 أحرف أو أكثر مع حرف كبير وحرف صغير ورقم ورمز خاص.'],
  ['Deployment setup key is required.', 'مفتاح إعداد النشر مطلوب.'],
]);

const sharedHindiTranslations = new Map<string, string>([
  ['Remove filter', 'फ़िल्टर हटाएँ'],
  ['Form actions', 'फ़ॉर्म कार्रवाइयाँ'],
  ['Breadcrumb', 'नेविगेशन पथ'],
  ['Image', 'इमेज'],
  ['Only JPEG, PNG or WebP images are allowed.', 'केवल JPEG, PNG या WebP इमेज की अनुमति है।'],
  ['Image must be 5 MB or smaller.', 'इमेज 5 MB या उससे छोटी होनी चाहिए।'],
  ['Image upload failed.', 'इमेज अपलोड नहीं हो सकी।'],
  ['Choose {label}', '{label} चुनें'],
  ['JPEG, PNG or WebP - maximum 5 MB', 'JPEG, PNG या WebP - अधिकतम 5 MB'],
  ['Uploading...', 'अपलोड हो रहा है...'],
  ['Change image', 'इमेज बदलें'],
  ['Upload image', 'इमेज अपलोड करें'],
  ['Remove {label} {index}', '{label} {index} हटाएँ'],
  ['Add image ({current}/{maximum})', 'इमेज जोड़ें ({current}/{maximum})'],
]);

const arabicSources: readonly TranslationSource[] = [
  settingsArabicTranslations,
  foundationArabicTranslations,
  appointmentArabicTranslations,
  dashboardArabicTranslations,
  reportArabicTranslations,
  sharedArabicTranslations,
  arabicTranslationsRecent,
  arabicPhase4Translations,
  arabicPhase3Translations,
  arabicPhase2Translations,
  arabicTranslationsRuntime,
  arabicTranslationsSupplement,
  arabicTranslations,
];

const hindiSources: readonly TranslationSource[] = [
  settingsHindiTranslations,
  foundationHindiTranslations,
  appointmentHindiTranslations,
  dashboardHindiTranslations,
  reportHindiTranslations,
  sharedHindiTranslations,
  hindiTranslationsRecent,
  hindiTranslations,
];

export function translateAdminText(
  locale: AdminTranslationLocale,
  source: string,
  values?: AdminTranslationValues,
): string {
  const template = locale === 'ar'
    ? translateArabic(source)
    : locale === 'hi'
      ? translateHindi(source)
      : source;
  return interpolate(template, values);
}

function translateArabic(source: string): string {
  for (const translations of arabicSources) {
    const translated = translations.get(source);
    if (translated !== undefined) return translated;
  }

  return translateArabicAdministrationApiMessage(source) ?? source;
}

function translateHindi(source: string): string {
  for (const translations of hindiSources) {
    const translated = translations.get(source);
    if (translated !== undefined) return translated;
  }
  return source;
}

function interpolate(source: string, values?: AdminTranslationValues): string {
  if (!values) return source;
  return source.replace(/\{(\w+)\}/g, (match, key: string) =>
    Object.prototype.hasOwnProperty.call(values, key) ? String(values[key]) : match,
  );
}

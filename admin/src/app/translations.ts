import { translateArabicAdministrationApiMessage } from './arabicAdministrationApiMessages';
import { arabicPhase2Translations } from './arabicPhase2Translations';
import { arabicPhase3Translations } from './arabicPhase3Translations';
import { arabicPhase4Translations } from './arabicPhase4Translations';
import { arabicTranslations } from './arabicTranslations';
import { arabicTranslationsRuntime } from './arabicTranslationsRuntime';
import { arabicTranslationsSupplement } from './arabicTranslationsSupplement';

export type AdminTranslationValues = Record<string, string | number>;

type TranslationSource = ReadonlyMap<string, string>;

const sharedArabicTranslations = new Map<string, string>([
  ['Current branch', 'الفرع الحالي'],
  ['Switching branch', 'جارٍ تبديل الفرع'],
  ['Unable to switch branch.', 'تعذر تبديل الفرع.'],
  ['Branches & Administration', 'الفروع والإدارة'],
  ['Branches, users, access and settings', 'الفروع والمستخدمون والصلاحيات والإعدادات'],
  ['Manage branches, user access and salon-level configuration. Every write is permission checked, branch aware and audited.', 'إدارة الفروع وصلاحيات المستخدمين وإعدادات الصالون. يتم التحقق من كل تعديل وتسجيله حسب الفرع والصلاحيات.'],
  ['Default', 'افتراضي'],
]);

const arabicSources: readonly TranslationSource[] = [
  sharedArabicTranslations,
  arabicPhase4Translations,
  arabicPhase3Translations,
  arabicPhase2Translations,
  arabicTranslationsRuntime,
  arabicTranslationsSupplement,
  arabicTranslations,
];

export function translateAdminText(
  locale: 'en' | 'ar',
  source: string,
  values?: AdminTranslationValues,
): string {
  const template = locale === 'ar' ? translateArabic(source) : source;
  return interpolate(template, values);
}

function translateArabic(source: string): string {
  for (const translations of arabicSources) {
    const translated = translations.get(source);
    if (translated !== undefined) return translated;
  }

  return translateArabicAdministrationApiMessage(source) ?? source;
}

function interpolate(source: string, values?: AdminTranslationValues): string {
  if (!values) return source;
  return source.replace(/\{(\w+)\}/g, (match, key: string) =>
    Object.prototype.hasOwnProperty.call(values, key) ? String(values[key]) : match,
  );
}

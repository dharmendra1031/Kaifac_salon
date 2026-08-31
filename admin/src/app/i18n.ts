import { english } from '../../../translations/english';
import { arabic, translateArabicAdminApiMessage } from '../../../translations/arabic';
import { hindi } from '../../../translations/hindi';

export type AdminTranslationValues = Record<string, string | number>;
export type AdminTranslationLocale = 'en' | 'ar' | 'hi';

const dictionaries: Record<AdminTranslationLocale, ReadonlyMap<string, string>> = {
  en: english.admin,
  ar: arabic.admin,
  hi: hindi.admin,
};

export function translateAdminText(
  locale: AdminTranslationLocale,
  source: string,
  values?: AdminTranslationValues,
): string {
  const translated = dictionaries[locale].get(source)
    ?? (locale === 'ar' ? translateArabicAdminApiMessage(source) : undefined)
    ?? source;
  return interpolate(translated, values);
}

function interpolate(source: string, values?: AdminTranslationValues): string {
  if (!values) return source;
  return source.replace(/\{(\w+)\}/g, (match, key: string) =>
    Object.prototype.hasOwnProperty.call(values, key) ? String(values[key]) : match,
  );
}

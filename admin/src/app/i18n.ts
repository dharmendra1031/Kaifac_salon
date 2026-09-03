import { english } from '../../../translations/english';
import { arabic } from '../../../translations/arabic';
import { hindi } from '../../../translations/hindi';

export type AdminTranslationValues = Record<string, string | number>;
export type AdminTranslationLocale = 'en' | 'ar' | 'hi';

const dictionaries = {
  en: english.admin,
  ar: arabic.admin,
  hi: hindi.admin,
} as const;

function interpolate(template: string, values?: AdminTranslationValues): string {
  if (!values) return template;
  return template.replace(/\{(\w+)\}/g, (match, key: string) =>
    Object.prototype.hasOwnProperty.call(values, key) ? String(values[key]) : match,
  );
}

// Translation text sirf root /translations ki 3 language files me rahega; yeh file resolver-only hai.
export function translateAdminText(
  locale: AdminTranslationLocale,
  source: string,
  values?: AdminTranslationValues,
): string {
  const template = locale === 'en' ? source : (dictionaries[locale].get(source) ?? source);
  return interpolate(template, values);
}

import type { AdminLocale } from './LocaleProvider';

const localeTags: Record<AdminLocale, string> = {
  en: 'en',
  ar: 'ar-KW',
  hi: 'hi-IN',
};

export function adminLocaleTag(locale: AdminLocale): string {
  return localeTags[locale] ?? localeTags.en;
}

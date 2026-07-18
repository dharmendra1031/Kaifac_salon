import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import { translateArabicAdministrationApiMessage } from './arabicAdministrationApiMessages';
import { arabicPhase2Translations } from './arabicPhase2Translations';
import { arabicPhase3Translations } from './arabicPhase3Translations';
import { arabicPhase4Translations } from './arabicPhase4Translations';
import { arabicTranslations } from './arabicTranslations';
import { arabicTranslationsRuntime } from './arabicTranslationsRuntime';
import { arabicTranslationsSupplement } from './arabicTranslationsSupplement';

export type AdminLocale = 'en' | 'ar';

type TranslationValues = Record<string, string | number>;

interface LocaleContextValue {
  locale: AdminLocale;
  direction: 'ltr' | 'rtl';
  setLocale: (locale: AdminLocale) => void;
  t: (source: string, values?: TranslationValues) => string;
}

const storageKey = 'kaifac.admin.locale';
const LocaleContext = createContext<LocaleContextValue | null>(null);

function initialLocale(): AdminLocale {
  try {
    const stored = localStorage.getItem(storageKey);
    if (stored === 'en' || stored === 'ar') return stored;
  } catch {
    // Browser storage may be unavailable in restricted contexts.
  }
  return navigator.language.toLowerCase().startsWith('ar') ? 'ar' : 'en';
}

function interpolate(source: string, values?: TranslationValues): string {
  if (!values) return source;
  return source.replace(/\{(\w+)\}/g, (match, key: string) =>
    Object.prototype.hasOwnProperty.call(values, key) ? String(values[key]) : match,
  );
}

export function LocaleProvider({ children }: { children: ReactNode }) {
  const [locale, setLocaleState] = useState<AdminLocale>(initialLocale);
  const direction = locale === 'ar' ? 'rtl' : 'ltr';

  useEffect(() => {
    try {
      localStorage.setItem(storageKey, locale);
    } catch {
      // Language switching still works in memory when persistence is blocked.
    }
    document.documentElement.lang = locale;
    document.documentElement.dir = direction;
  }, [direction, locale]);

  const setLocale = useCallback((next: AdminLocale) => setLocaleState(next), []);
  const t = useCallback(
    (source: string, values?: TranslationValues) => {
      const translated = locale === 'ar'
        ? arabicPhase4Translations.get(source) ??
          arabicPhase3Translations.get(source) ??
          arabicPhase2Translations.get(source) ??
          arabicTranslationsRuntime.get(source) ??
          arabicTranslationsSupplement.get(source) ??
          arabicTranslations.get(source) ??
          translateArabicAdministrationApiMessage(source) ??
          source
        : source;
      return interpolate(translated, values);
    },
    [locale],
  );
  const value = useMemo<LocaleContextValue>(
    () => ({ locale, direction, setLocale, t }),
    [direction, locale, setLocale, t],
  );

  return <LocaleContext.Provider value={value}>{children}</LocaleContext.Provider>;
}

export function useLocale(): LocaleContextValue {
  const value = useContext(LocaleContext);
  if (!value) throw new Error('useLocale must be used inside LocaleProvider.');
  return value;
}

export function LanguageSelect({ compact = false }: { compact?: boolean }) {
  const { locale, setLocale, t } = useLocale();
  return (
    <label className={`language-select ${compact ? 'language-select--compact' : ''}`}>
      {!compact && <span>{t('Language')}</span>}
      <select
        aria-label={t('Language')}
        value={locale}
        onChange={(event) => setLocale(event.target.value === 'ar' ? 'ar' : 'en')}
      >
        <option value="en">{t('English')}</option>
        <option value="ar">{t('Arabic')}</option>
      </select>
    </label>
  );
}

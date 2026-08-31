import { SelectInput } from '../shared/ui';
import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
import {
  translateAdminText,
  type AdminTranslationLocale,
  type AdminTranslationValues,
} from './translations';

export type AdminLocale = AdminTranslationLocale;

interface LocaleContextValue {
  locale: AdminLocale;
  direction: 'ltr' | 'rtl';
  setLocale: (locale: AdminLocale) => void;
  t: (source: string, values?: AdminTranslationValues) => string;
}

const storageKey = 'SALON.admin.locale';
const LocaleContext = createContext<LocaleContextValue | null>(null);

function isAdminLocale(value: string | null): value is AdminLocale {
  return value === 'en' || value === 'ar' || value === 'hi';
}

function initialLocale(): AdminLocale {
  try {
    const stored = localStorage.getItem(storageKey);
    if (isAdminLocale(stored)) return stored;
  } catch {
    // Browser storage may be unavailable in restricted contexts.
  }

  const browserLanguage = navigator.language.toLowerCase();
  if (browserLanguage.startsWith('ar')) return 'ar';
  if (browserLanguage.startsWith('hi')) return 'hi';
  return 'en';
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
    (source: string, values?: AdminTranslationValues) =>
      translateAdminText(locale, source, values),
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
      <SelectInput
        aria-label={t('Language')}
        value={locale}
        onChange={(event) => setLocale(event.target.value as AdminLocale)}
      >
        <option value="en">{t('English')}</option>
        <option value="ar">{t('Arabic')}</option>
        <option value="hi">{t('Hindi')}</option>
      </SelectInput>
    </label>
  );
}

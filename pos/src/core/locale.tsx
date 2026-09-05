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
  posTranslations,
  type PosLocale,
  type PosTranslationKey,
  type PosTranslationValues,
} from './i18n';

export type { PosLocale } from './i18n';

interface LocaleContextValue {
  locale: PosLocale;
  direction: 'ltr' | 'rtl';
  setLocale: (locale: PosLocale) => void;
  t: (key: PosTranslationKey, values?: PosTranslationValues) => string;
}

const LocaleContext = createContext<LocaleContextValue | null>(null);
const storageKey = 'SALON.pos.locale';

function isPosLocale(value: string | null): value is PosLocale {
  return value === 'en' || value === 'ar' || value === 'hi';
}

function readInitialLocale(): PosLocale {
  try {
    const saved = localStorage.getItem(storageKey);
    if (isPosLocale(saved)) return saved;
  } catch {
    // Restricted browser storage does not block language selection.
  }

  const browserLanguage = navigator.language.toLowerCase();
  if (browserLanguage.startsWith('ar')) return 'ar';
  if (browserLanguage.startsWith('hi')) return 'hi';
  return 'en';
}

function interpolate(template: string, values?: PosTranslationValues): string {
  if (!values) return template;
  return template.replace(/\{(\w+)\}/g, (match, key: string) =>
    Object.prototype.hasOwnProperty.call(values, key) ? String(values[key]) : match,
  );
}

export function PosLocaleProvider({ children }: { children: ReactNode }) {
  const [locale, setLocale] = useState<PosLocale>(readInitialLocale);
  const direction = locale === 'ar' ? 'rtl' : 'ltr';

  useEffect(() => {
    document.documentElement.lang = locale;
    document.documentElement.dir = direction;
    try {
      localStorage.setItem(storageKey, locale);
    } catch {
      // The in-memory language choice remains usable.
    }
  }, [direction, locale]);

  const translate = useCallback(
    (key: PosTranslationKey, values?: PosTranslationValues) =>
      interpolate(posTranslations[locale][key], values),
    [locale],
  );
  const value = useMemo<LocaleContextValue>(
    () => ({
      locale,
      direction,
      setLocale,
      t: translate,
    }),
    [direction, locale, translate],
  );

  return <LocaleContext.Provider value={value}>{children}</LocaleContext.Provider>;
}

export function usePosLocale(): LocaleContextValue {
  const value = useContext(LocaleContext);
  if (!value) throw new Error('usePosLocale must be used inside PosLocaleProvider.');
  return value;
}

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';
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

function translateArabicApiMessage(source: string): string | undefined {
  const fiscalDayMatch = /^Fiscal start day cannot exceed (\d+) for the selected month\.$/.exec(source);
  if (fiscalDayMatch?.[1]) {
    return `لا يمكن أن يتجاوز يوم بدء السنة المالية ${fiscalDayMatch[1]} للشهر المحدد.`;
  }

  const unavailableLanguagesMatch = /^Required language catalog entries are unavailable: (.+)\.$/.exec(source);
  if (unavailableLanguagesMatch?.[1]) {
    return `إدخالات اللغات المطلوبة غير متاحة في الدليل: ${unavailableLanguagesMatch[1]}.`;
  }

  const requiredLanguagesMatch = /^Required salon languages cannot be disabled: (.+)\.$/.exec(source);
  if (requiredLanguagesMatch?.[1]) {
    return `لا يمكن تعطيل لغات الصالون المطلوبة: ${requiredLanguagesMatch[1]}.`;
  }

  const templateLanguagesMatch = /^Deactivate active notification templates before disabling these languages: (.+)\.$/.exec(source);
  if (templateLanguagesMatch?.[1]) {
    return `عطّل قوالب الإشعارات النشطة قبل تعطيل هذه اللغات: ${templateLanguagesMatch[1]}.`;
  }

  const missingConsolePermissionsMatch = /^This role update would remove your own Administration Console access\. Missing permissions: (.+)\.$/.exec(source);
  if (missingConsolePermissionsMatch?.[1]) {
    return `سيؤدي تحديث الدور هذا إلى إزالة وصولك إلى وحدة الإدارة. الصلاحيات المفقودة: ${missingConsolePermissionsMatch[1]}.`;
  }

  const permissionsMatch = /^Salon-level permissions are required: (.+)\.$/.exec(source);
  if (permissionsMatch?.[1]) {
    return `صلاحيات على مستوى الصالون مطلوبة: ${permissionsMatch[1]}.`;
  }

  const permissionMatch = /^Salon-level permission '(.+)' is required\.$/.exec(source);
  if (permissionMatch?.[1]) {
    return `الصلاحية '${permissionMatch[1]}' مطلوبة على مستوى الصالون.`;
  }

  const phoneLengthMatch = /^Phone number must contain between (\d+) and (\d+) digits after the country code\.$/.exec(source);
  if (phoneLengthMatch?.[1] && phoneLengthMatch[2]) {
    return `يجب أن يحتوي رقم الهاتف على ما بين ${phoneLengthMatch[1]} و${phoneLengthMatch[2]} أرقام بعد رمز الدولة.`;
  }

  const requestFailedMatch = /^Request failed \((\d+)\)$/.exec(source);
  if (requestFailedMatch?.[1]) {
    return `فشل الطلب (${requestFailedMatch[1]})`;
  }

  return undefined;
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
        ? arabicTranslationsRuntime.get(source) ??
          arabicTranslationsSupplement.get(source) ??
          arabicTranslations.get(source) ??
          translateArabicApiMessage(source) ??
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

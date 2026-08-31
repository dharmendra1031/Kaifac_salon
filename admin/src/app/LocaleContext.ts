import { createContext, useContext } from 'react';
import type { AdminTranslationLocale, AdminTranslationValues } from './translations';

export type AdminLocale = AdminTranslationLocale;

export interface LocaleContextValue {
  locale: AdminLocale;
  direction: 'ltr' | 'rtl';
  setLocale: (locale: AdminLocale) => void;
  t: (source: string, values?: AdminTranslationValues) => string;
}

export const LocaleContext = createContext<LocaleContextValue | null>(null);

export function useAdminLocaleContext(): LocaleContextValue {
  const value = useContext(LocaleContext);
  if (!value) throw new Error('Locale context must be used inside LocaleProvider.');
  return value;
}
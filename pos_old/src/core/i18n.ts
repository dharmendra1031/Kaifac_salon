import { english } from '../../../translations/english';
import { arabic } from '../../../translations/arabic';
import { hindi } from '../../../translations/hindi';

export type PosLocale = 'en' | 'ar' | 'hi';
export type PosTranslationValues = Record<string, string | number>;

export type PosTranslationDictionary = { [K in keyof typeof english.pos.base]: string };
export type PosTranslationKey = keyof PosTranslationDictionary;
export type CheckoutTranslationDictionary = { [K in keyof typeof english.pos.checkout]: string };
export type NewCustomerTranslationDictionary = {
  [K in keyof typeof english.pos.newCustomer]: string;
};
export type PosToolsTranslationDictionary = { [K in keyof typeof english.pos.tools]: string };

// Teen central language files ka same section-shape POS ko typed dictionaries ke roop me milta hai.
export const posTranslations: Record<PosLocale, PosTranslationDictionary> = {
  en: english.pos.base,
  ar: arabic.pos.base,
  hi: hindi.pos.base,
};

export const checkoutTranslations: Record<PosLocale, CheckoutTranslationDictionary> = {
  en: english.pos.checkout,
  ar: arabic.pos.checkout,
  hi: hindi.pos.checkout,
};

export const newCustomerTranslations: Record<PosLocale, NewCustomerTranslationDictionary> = {
  en: english.pos.newCustomer,
  ar: arabic.pos.newCustomer,
  hi: hindi.pos.newCustomer,
};

export const posToolsTranslations: Record<PosLocale, PosToolsTranslationDictionary> = {
  en: english.pos.tools,
  ar: arabic.pos.tools,
  hi: hindi.pos.tools,
};

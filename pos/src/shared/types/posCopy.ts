import { checkoutTranslations } from '../../core/i18n';

/** Shared checkout-screen copy contract passed to presentation-only features. */
export type PosCheckoutCopy = (typeof checkoutTranslations)['en'];

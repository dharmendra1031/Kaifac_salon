import { posToolsTranslations } from '../../core/i18n';

export type PosToolTab = 'held' | 'barcode' | 'benefits' | 'register';
export type PosToolsCopy = (typeof posToolsTranslations)['en'];

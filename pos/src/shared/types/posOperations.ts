import { posToolsTranslations } from '../../core/i18n';

/** Copy contract shared by the operational POS panels. */
export type PosOperationsCopy = (typeof posToolsTranslations)['en'];

export type PosToolTab = 'held' | 'barcode' | 'benefits' | 'register' | 'reports';

/** Typed shell command. The sequence allows the same target to be requested repeatedly. */
export interface PosOpenRequest<TTarget> {
  sequence: number;
  target: TTarget;
}

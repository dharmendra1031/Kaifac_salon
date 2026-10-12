import type { PosLocale } from '../../core/locale';
import type { PosOperationsCopy } from '../../shared/types/posOperations';
import type { HeldBillServicePreview } from './heldBillsApi';

export function servicePreviewText(
  preview: HeldBillServicePreview,
  locale: PosLocale,
  copy: PosOperationsCopy,
): string {
  const service =
    (locale === 'ar' ? preview.nameArabic : preview.nameEnglish) ||
    preview.nameEnglish ||
    preview.nameArabic;
  const staff =
    (locale === 'ar' ? preview.employeeNameArabic : preview.employeeNameEnglish) ||
    preview.employeeNameEnglish ||
    preview.employeeNameArabic ||
    (preview.hasAssignedEmployee ? copy.staffUnavailable : copy.staffNotSelected);
  return `${service}: ${staff}`;
}

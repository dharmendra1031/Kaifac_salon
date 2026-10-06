import { usePosLocale } from '../../core/locale';
import {
  joinDiscountReason,
  maxCustomDiscountReasonLength,
  splitDiscountReason,
} from './discountReasons';

interface Props {
  disabled?: boolean;
  options: string[];
  reason: string;
  onChange: (reason: string) => void;
}

export function DiscountReasonField({ disabled, options, reason, onChange }: Props) {
  const { t } = usePosLocale();
  const { preset, custom } = splitDiscountReason(reason, options);

  return (
    <>
      <select
        aria-label={t('discountReason')}
        disabled={disabled}
        onChange={(event) => onChange(joinDiscountReason(event.target.value, custom))}
        value={preset}
      >
        <option value="">{t('optional')}</option>
        {options.map((item) => (
          <option key={item} value={item}>
            {item}
          </option>
        ))}
      </select>
      <input
        aria-label={`${t('discountReason')} (${t('optional')})`}
        disabled={disabled}
        maxLength={maxCustomDiscountReasonLength(preset)}
        onChange={(event) => onChange(joinDiscountReason(preset, event.target.value))}
        placeholder={`${t('discountReason')} (${t('optional')})`}
        value={custom}
      />
    </>
  );
}

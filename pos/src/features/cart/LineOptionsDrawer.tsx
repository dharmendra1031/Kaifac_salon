import { usePosLocale } from '../../core/locale';
import type { PosEmployeeSummary } from '../../core/types';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';
import { formatMoney } from '../../shared/utils/formatters';
import { itemTypeLabel } from '../../shared/utils/itemTypes';
import type { CartLine as CartLineModel, LineDiscountDraft, LineOverrideDraft } from './cartTypes';
import { DiscountReasonField } from './DiscountReasonField';

export interface LineOptionsDrawerProps {
  canAdjust: boolean;
  copy: CheckoutCopy;
  currency: string;
  digits: number;
  discountReasons: string[];
  eligibleEmployees: PosEmployeeSummary[];
  employeeId: number | null;
  invalidEmployeeSelection: boolean;
  isLoadingEmployees: boolean;
  line: CartLineModel;
  lineDiscount: LineDiscountDraft;
  lineName: string;
  lineOverride: LineOverrideDraft;
  onClear: () => void;
  onClose: () => void;
  onDiscountChange: (value: LineDiscountDraft) => void;
  onEmployeeChange: (employeeId: number | null) => void;
  onOverrideChange: (value: LineOverrideDraft) => void;
  open: boolean;
}

export function LineOptionsDrawer({
  canAdjust,
  copy,
  currency,
  digits,
  discountReasons,
  eligibleEmployees,
  employeeId,
  invalidEmployeeSelection,
  isLoadingEmployees,
  line,
  lineDiscount,
  lineName,
  lineOverride,
  onClear,
  onClose,
  onDiscountChange,
  onEmployeeChange,
  onOverrideChange,
  open,
}: LineOptionsDrawerProps) {
  const { locale, t } = usePosLocale();

  if (!open) return null;

  return (
    <section className="enterprise-drawer-shell modern-line-options line-adjustments">
      <button
        className="enterprise-drawer-backdrop"
        aria-label={copy.close}
        onClick={onClose}
        type="button"
      />
      <aside
        className="enterprise-drawer-panel"
        role="dialog"
        aria-modal="true"
        aria-label={lineName}
      >
        <header>
          <div>
            <small>{itemTypeLabel(line.type, copy)}</small>
            <h3>{lineName}</h3>
          </div>
          <button aria-label={copy.close} onClick={onClose} type="button">
            ×
          </button>
        </header>
        <div className="modern-line-options__content">
          {line.type === 'SERVICE' && (
            <label className="line-employee-field">
              <span>{copy.employee}</span>
              <select
                disabled={isLoadingEmployees}
                onChange={(event) =>
                  onEmployeeChange(event.target.value ? Number(event.target.value) : null)
                }
                value={employeeId ?? ''}
              >
                <option value="">{copy.unassigned}</option>
                {invalidEmployeeSelection && employeeId !== null && (
                  <option value={employeeId} disabled>
                    {copy.invalidEmployeeSelection} (#{employeeId})
                  </option>
                )}
                {eligibleEmployees.map((employee) => (
                  <option key={employee.id} value={employee.id}>
                    {employee.code} ·{' '}
                    {locale === 'ar' && employee.nameArabic.trim()
                      ? employee.nameArabic
                      : employee.nameEnglish}
                  </option>
                ))}
              </select>
              {invalidEmployeeSelection && (
                <small role="alert">{copy.invalidEmployeeSelection}</small>
              )}
            </label>
          )}
          {!canAdjust ? (
            <small>{copy.adjustmentPermission}</small>
          ) : (
            <>
              <fieldset>
                <legend>{copy.lineDiscount}</legend>
                <select
                  onChange={(event) =>
                    onDiscountChange({
                      ...lineDiscount,
                      calculationMethod:
                        event.target.value === 'PERCENTAGE' ? 'PERCENTAGE' : 'AMOUNT',
                    })
                  }
                  value={lineDiscount.calculationMethod}
                >
                  <option value="AMOUNT">{t('amount')}</option>
                  <option value="PERCENTAGE">{t('percentage')}</option>
                </select>
                <input
                  min="0"
                  onChange={(event) =>
                    onDiscountChange({ ...lineDiscount, valueText: event.target.value })
                  }
                  placeholder={t('discountValue')}
                  type="number"
                  value={lineDiscount.valueText}
                />
                <DiscountReasonField
                  options={discountReasons}
                  onChange={(reason) => onDiscountChange({ ...lineDiscount, reason })}
                  reason={lineDiscount.reason}
                />
              </fieldset>
              <fieldset>
                <legend>{copy.priceOverride}</legend>
                <small>
                  {copy.catalogPrice}: {formatMoney(line.unitPrice, currency, digits)}
                </small>
                <input
                  min="0"
                  onChange={(event) =>
                    onOverrideChange({ ...lineOverride, priceText: event.target.value })
                  }
                  placeholder={copy.chargedPrice}
                  step={10 ** -digits}
                  type="number"
                  value={lineOverride.priceText}
                />
                <input
                  onChange={(event) =>
                    onOverrideChange({ ...lineOverride, reason: event.target.value })
                  }
                  placeholder={t('discountReason')}
                  value={lineOverride.reason}
                />
              </fieldset>
              <button className="modern-secondary-button" onClick={onClear} type="button">
                {copy.clearLineOptions}
              </button>
            </>
          )}
        </div>
      </aside>
    </section>
  );
}

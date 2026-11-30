import { useMemo } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosEmployeeSummary, PosSaleQuote } from '../../core/types';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';
import { formatMoney } from '../../shared/utils/formatters';
import { canPerformService } from '../../shared/utils/employeeEligibility';
import {
  emptyLineDiscount,
  emptyLineOverride,
  type CartLine as CartLineModel,
  type LineDiscountDraft,
  type LineOverrideDraft,
} from './cartTypes';
import { LineOptionsDrawer } from './LineOptionsDrawer';

export interface CartLineProps {
  canAdjust: boolean;
  copy: CheckoutCopy;
  currency: string;
  digits: number;
  discountReasons: string[];
  employeeId: number | null;
  employees: PosEmployeeSummary[];
  isLoadingEmployees: boolean;
  line: CartLineModel;
  lineDiscount?: LineDiscountDraft;
  lineOverride?: LineOverrideDraft;
  onClearOptions: () => void;
  onCloseOptions: () => void;
  onDiscountChange: (value: LineDiscountDraft) => void;
  onEmployeeChange: (employeeId: number | null) => void;
  onOpenOptions: () => void;
  onOverrideChange: (value: LineOverrideDraft) => void;
  onQuantityChange: (next: number) => void;
  onRemove: () => void;
  optionsOpen: boolean;
  quotedLine?: PosSaleQuote['lines'][number];
}

export function CartLine({
  canAdjust,
  copy,
  currency,
  digits,
  discountReasons,
  employeeId,
  employees,
  isLoadingEmployees,
  line,
  lineDiscount = emptyLineDiscount,
  lineOverride = emptyLineOverride,
  onClearOptions,
  onCloseOptions,
  onDiscountChange,
  onEmployeeChange,
  onOpenOptions,
  onOverrideChange,
  onQuantityChange,
  onRemove,
  optionsOpen,
  quotedLine,
}: CartLineProps) {
  const { locale } = usePosLocale();
  const eligibleEmployees = useMemo(
    () =>
      line.type === 'SERVICE'
        ? employees.filter((employee) => canPerformService(employee, line.id))
        : [],
    [employees, line.id, line.type],
  );
  const assignedEmployee = eligibleEmployees.find((employee) => employee.id === employeeId);
  const invalidEmployeeSelection =
    line.type === 'SERVICE' && employeeId !== null && !isLoadingEmployees && !assignedEmployee;
  const lineName = locale === 'ar' && line.nameArabic.trim() ? line.nameArabic : line.nameEnglish;
  const stockMaximum =
    line.type === 'PRODUCT' && line.trackStock
      ? Math.max(Math.floor(line.availableQuantity), 0)
      : undefined;
  const atStockLimit = stockMaximum != null && line.quantity >= stockMaximum;

  return (
    <article className="modern-cart-line enterprise-cart-line">
      <div className="modern-cart-line__main line-main">
        <div>
          <strong title={lineName}>{lineName}</strong>
          <small>
            {formatMoney(line.unitPrice, currency, digits)}
            {quotedLine ? ` · ${formatMoney(quotedLine.totalAmount, currency, digits)}` : ''}
          </small>
          {line.type === 'SERVICE' && (
            <span className="enterprise-cart-line__employee">
              {invalidEmployeeSelection
                ? copy.invalidEmployeeSelection
                : assignedEmployee
                  ? locale === 'ar' && assignedEmployee.nameArabic.trim()
                    ? assignedEmployee.nameArabic
                    : assignedEmployee.nameEnglish
                  : copy.unassigned}
            </span>
          )}
        </div>
        <div className="modern-quantity">
          <button
            aria-label={`${copy.decreaseQuantity}: ${lineName}`}
            onClick={() => onQuantityChange(line.quantity - 1)}
            type="button"
          >
            −
          </button>
          <input
            aria-label={`${lineName}: ${copy.itemInCart}`}
            max={stockMaximum}
            min="1"
            onChange={(event) => onQuantityChange(Number(event.target.value))}
            step="1"
            type="number"
            value={line.quantity}
          />
          <button
            aria-label={`${copy.increaseQuantity}: ${lineName}`}
            disabled={atStockLimit}
            onClick={() => onQuantityChange(line.quantity + 1)}
            title={
              atStockLimit
                ? copy.stockLimitReached.replace('{quantity}', String(stockMaximum))
                : undefined
            }
            type="button"
          >
            +
          </button>
        </div>
        <button
          className="modern-remove"
          aria-label={`${copy.removeItem}: ${lineName}`}
          onClick={onRemove}
          type="button"
        >
          ×
        </button>
        <button
          aria-controls={`line-options-${line.type}-${line.id}`}
          aria-expanded={optionsOpen}
          aria-label={`${copy.lineOptions}: ${lineName}`}
          className="enterprise-line-more"
          onClick={onOpenOptions}
          title={copy.lineOptions}
          type="button"
        >
          &#8943;
        </button>
      </div>
      <LineOptionsDrawer
        canAdjust={canAdjust}
        copy={copy}
        currency={currency}
        digits={digits}
        discountReasons={discountReasons}
        eligibleEmployees={eligibleEmployees}
        employeeId={employeeId}
        invalidEmployeeSelection={invalidEmployeeSelection}
        isLoadingEmployees={isLoadingEmployees}
        line={line}
        lineDiscount={lineDiscount}
        lineName={lineName}
        lineOverride={lineOverride}
        onClear={onClearOptions}
        onClose={onCloseOptions}
        onDiscountChange={onDiscountChange}
        onEmployeeChange={onEmployeeChange}
        onOverrideChange={onOverrideChange}
        open={optionsOpen}
      />
    </article>
  );
}

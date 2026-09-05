import { checkoutTranslations } from '../../core/i18n';
import type { PosCatalogItem, PosSaleDraft } from '../../core/types';
import { posItemKey, type PosItemIdentity } from '../../shared/utils/itemTypes';

type CheckoutCopy = (typeof checkoutTranslations)['en'];

type CheckoutMobileView = 'catalog' | 'cart';

export const APPOINTMENT_SERVICE_LOCK_MESSAGE =
  'Detach the appointment before changing its service lines or employee assignments.';

interface CheckoutCatalogActionsOptions {
  addItem: (item: PosCatalogItem) => void;
  canManageCustomers: boolean;
  changeQuantity: (item: PosItemIdentity, quantity: number) => void;
  copy: CheckoutCopy;
  draftLines: PosSaleDraft['lines'];
  hasAppointment: boolean;
  hasSelectedCustomer: boolean;
  markCatalogItemAdded: (item: PosCatalogItem) => void;
  mergeIntoCatalog: (items: PosCatalogItem[]) => void;
  removeCartLine: (item: PosItemIdentity) => void;
  setError: (value: string | null) => void;
  setIsCustomerPanelOpen: (value: boolean) => void;
  setIsNewCustomerOpen: (value: boolean) => void;
  setMobileView: (value: CheckoutMobileView) => void;
  setPendingCustomerRequiredItem: (value: PosCatalogItem | null) => void;
  setLineEmployee: (lineKey: string, employeeId: number | null) => void;
}

/** Cross-feature actions for adding catalog items to the active sale. */
export function createCheckoutCatalogActions({
  addItem,
  canManageCustomers,
  changeQuantity,
  copy,
  draftLines,
  hasAppointment,
  hasSelectedCustomer,
  markCatalogItemAdded,
  mergeIntoCatalog,
  removeCartLine,
  setError,
  setIsCustomerPanelOpen,
  setIsNewCustomerOpen,
  setMobileView,
  setPendingCustomerRequiredItem,
  setLineEmployee,
}: CheckoutCatalogActionsOptions) {
  function appointmentLocks(item: PosItemIdentity): boolean {
    if (!hasAppointment || item.type !== 'SERVICE') return false;
    setError(APPOINTMENT_SERVICE_LOCK_MESSAGE);
    return true;
  }

  function commit(item: PosCatalogItem, employeeId?: number) {
    const existingLine = draftLines.find((line) => line.id === item.id && line.type === item.type);
    const stockMaximum =
      item.type === 'PRODUCT' && item.trackStock
        ? Math.max(Math.floor(item.availableQuantity), 0)
        : null;
    if (
      stockMaximum != null &&
      (stockMaximum === 0 || Boolean(existingLine && existingLine.quantity >= stockMaximum))
    ) {
      setError(copy.stockLimitReached.replace('{quantity}', String(stockMaximum)));
      return;
    }

    mergeIntoCatalog([item]);
    setError(null);
    addItem(item);
    if (item.type === 'SERVICE' && employeeId) setLineEmployee(posItemKey(item), employeeId);
    markCatalogItemAdded(item);
  }

  function add(item: PosCatalogItem, employeeId?: number) {
    if (appointmentLocks(item)) return;
    if (item.type === 'SERVICE' && !employeeId) {
      setError('Please select an employee for this service.');
      return;
    }
    if ((item.type === 'MEMBERSHIP' || item.type === 'PACKAGE') && !hasSelectedCustomer) {
      setError(copy.customerRequiredForBenefits);
      setPendingCustomerRequiredItem(item);
      if (canManageCustomers) {
        setIsNewCustomerOpen(true);
      } else {
        setIsCustomerPanelOpen(true);
        setMobileView('cart');
      }
      return;
    }
    commit(item, employeeId);
  }

  function changeLineQuantity(item: PosCatalogItem, next: number) {
    if (appointmentLocks(item) || !Number.isFinite(next)) return;
    if (next <= 0) {
      removeCartLine(item);
      return;
    }

    const stockMaximum =
      item.type === 'PRODUCT' && item.trackStock
        ? Math.max(Math.floor(item.availableQuantity), 0)
        : null;
    if (stockMaximum === 0) {
      removeCartLine(item);
      setError(copy.stockLimitReached.replace('{quantity}', '0'));
      return;
    }
    if (stockMaximum != null && next > stockMaximum) {
      changeQuantity(item, stockMaximum);
      setError(copy.stockLimitReached.replace('{quantity}', String(stockMaximum)));
      return;
    }

    setError(null);
    changeQuantity(item, next);
  }

  function removeLine(item: PosItemIdentity) {
    if (appointmentLocks(item)) return;
    setError(null);
    removeCartLine(item);
  }

  return { add, changeLineQuantity, commit, removeLine };
}

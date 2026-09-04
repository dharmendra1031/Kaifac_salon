import { checkoutTranslations } from '../../core/i18n';
import type { PosCatalogItem, PosCustomerSummary, PosSaleDraft } from '../../core/types';
import type { CreatedCustomer } from '../customers/NewCustomerModal';

type CheckoutCopy = (typeof checkoutTranslations)['en'];
type CheckoutMobileView = 'catalog' | 'cart';

interface CheckoutCustomerActionsOptions {
  applyIdentity: (
    customerId: number | null,
    code: string,
    name: string,
    mobile: string | null,
  ) => void;
  cancelAppointmentDetails: () => void;
  clearCustomer: () => void;
  commitPendingItem: (item: PosCatalogItem) => void;
  copy: CheckoutCopy;
  draftLines: PosSaleDraft['lines'];
  isCustomerPanelOpen: boolean;
  pendingItem: PosCatalogItem | null;
  selectCustomerIdentity: (customer: PosCustomerSummary) => void;
  setContextNotice: (value: string | null) => void;
  setError: (value: string | null) => void;
  setIsCustomerPanelOpen: (value: boolean) => void;
  setIsNewCustomerOpen: (value: boolean) => void;
  setMobileView: (value: CheckoutMobileView) => void;
  setPendingItem: (value: PosCatalogItem | null) => void;
  setSelectedAppointmentId: (value: number | null) => void;
}

/** Customer identity actions that coordinate checkout, appointments and benefit items. */
export function createCheckoutCustomerActions({
  applyIdentity,
  cancelAppointmentDetails,
  clearCustomer,
  commitPendingItem,
  copy,
  draftLines,
  isCustomerPanelOpen,
  pendingItem,
  selectCustomerIdentity,
  setContextNotice,
  setError,
  setIsCustomerPanelOpen,
  setIsNewCustomerOpen,
  setMobileView,
  setPendingItem,
  setSelectedAppointmentId,
}: CheckoutCustomerActionsOptions) {
  function select(customer: PosCustomerSummary) {
    cancelAppointmentDetails();
    selectCustomerIdentity(customer);
    setSelectedAppointmentId(null);
    setError(null);
    setIsCustomerPanelOpen(false);

    if (pendingItem) {
      commitPendingItem(pendingItem);
      setPendingItem(null);
    }
  }

  function clear() {
    const hasBenefitLines = draftLines.some(
      (line) => line.type === 'MEMBERSHIP' || line.type === 'PACKAGE',
    );
    if (hasBenefitLines) {
      setError(copy.customerRequiredForBenefits);
      return;
    }

    cancelAppointmentDetails();
    setSelectedAppointmentId(null);
    clearCustomer();
  }

  function created(customer: CreatedCustomer) {
    // New customer selection follows the same rule as selecting an existing customer:
    // any attached appointment belongs to the previous identity and must be detached first.
    cancelAppointmentDetails();
    setSelectedAppointmentId(null);
    applyIdentity(customer.id, customer.code, customer.fullName, customer.mobile);
    setError(null);
    setIsNewCustomerOpen(false);
    setIsCustomerPanelOpen(false);
    setContextNotice(copy.customerCreated);
    if (pendingItem) {
      commitPendingItem(pendingItem);
      setPendingItem(null);
      setMobileView('catalog');
    } else {
      setMobileView('cart');
    }
  }

  function toggle() {
    if (isCustomerPanelOpen) {
      setPendingItem(null);
      setIsCustomerPanelOpen(false);
      return;
    }

    // Sidebar/checkout customer action mobile par bhi actual customer drawer dikhaye.
    setMobileView('cart');
    setIsCustomerPanelOpen(true);
  }

  return { clear, created, select, toggle };
}

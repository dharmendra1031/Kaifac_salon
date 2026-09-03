import { useEffect, useRef, useState } from 'react';
import { checkoutTranslations } from '../../core/i18n';
import { usePosLocale } from '../../core/locale';
import type {
  PosCatalogItem,
  PosCustomerSummary,
  PosSession,
} from '../../core/types';
import type { PosToolTab } from '../../shared/types/posOperations';
import type { HeldCheckoutContext } from '../../shared/types/heldCheckout';
import { useAppointments } from '../appointments/useAppointments';
import { useAppointmentCheckoutFlow } from '../appointments/useAppointmentCheckoutFlow';
import { useCart } from '../cart/useCart';
import { useCatalog } from '../catalog/useCatalog';
import type { CreatedCustomer } from '../customers/NewCustomerModal';
import { useCustomerSelection } from '../customers/useCustomerSelection';
import { usePosSale } from '../sale/PosSaleProvider';
import {
  buildCheckoutSaleRequest,
  checkoutAdjustmentErrors,
} from './checkoutSale';
import { hasCheckoutDraftData } from './checkoutDerivedState';
import { useCheckoutUiState } from './useCheckoutUiState';
import { errorMessage } from '../../shared/utils/errors';
import { useCheckoutWorkspace } from './useCheckoutWorkspace';
import { useCheckoutPaymentFlow } from './useCheckoutPaymentFlow';

export interface UseCheckoutOptions {
  session: PosSession;
  onLogout: () => void;
  onOpenInvoices: () => void;
  onOpenTools: (tab: PosToolTab) => void;
  onSwitchBranch: (branchId: string) => Promise<void>;
}

/**
 * Checkout screen coordinator.
 *
 * Feature-local state lives in feature hooks. HTTP details live in checkoutApi.
 * Sale request/validation rules live in checkoutSale. Keep this hook focused on
 * coordination between those pieces and the active session.
 */
export function useCheckout({ session, onLogout, onOpenInvoices, onOpenTools, onSwitchBranch }: UseCheckoutOptions) {
  const { locale, t } = usePosLocale();
  const copy = checkoutTranslations[locale];

  const sessionIdentity = `${session.user.salonId}:${session.user.userId}:${session.user.currentBranchId}:${session.accessToken}`;

  const sale = usePosSale();
  const {
    draft,
    addItem,
    changeQuantity,
    reconcileCatalog,
    reset,
    setDiscount,
    setGuestMobile,
    setGuestName,
    setNotes,
  } = sale;
  const ui = useCheckoutUiState(draft);
  const {
    appointmentSelectRef, billOptionsDialogRef, billOptionsDraft, billOptionsError,
    billOptionsLauncherRef, isCartOptionsOpen, isCustomerPanelOpen, isNewCustomerOpen,
    isOnline, isPaymentOpen, isPaymentReviewOpen, mobileView, pendingCustomerRequiredItem,
    searchInputRef, setBillOptionsDraft, setBillOptionsError, setIsCartOptionsOpen,
    setIsCustomerPanelOpen, setIsNewCustomerOpen, setIsPaymentOpen, setIsPaymentReviewOpen,
    setMobileView, setPendingCustomerRequiredItem, setValidationAttempted, validationAttempted,
  } = ui;

  const catalog = useCatalog({
    accessToken: session.accessToken,
    branchId: draft.branchId,
    locale,
  });
  const cart = useCart(draft.lines, sale.removeItem);
  const appointments = useAppointments();
  const customerSelection = useCustomerSelection({
    accessToken: session.accessToken,
    searchFailedMessage: copy.customerSearchFailed,
    setGuestMobile,
    setGuestName,
    walkInCustomer: copy.walkInCustomer,
  });
  const selectedCustomer = customerSelection.selectedCustomer;

  const [error, setError] = useState<string | null>(null);
  const workspaceState = useCheckoutWorkspace({
    accessToken: session.accessToken,
    appointmentLoadFailed: copy.appointmentLoadFailed,
    branchId: draft.branchId,
    catalogLoadFailed: t('catalogLoadFailed'),
    draftLines: draft.lines,
    employeeLoadFailed: copy.employeeLoadFailed,
    permissionSignature: session.user.permissions.join('|'),
    reconcileCatalog,
    setAppointments: appointments.setAppointments,
    setCatalog: catalog.setCatalog,
    setCatalogSearchResults: catalog.setCatalogSearchResults,
    setError,
    setIsLoadingAppointments: appointments.setIsLoadingAppointments,
  });
  const {
    contextNotice,
    employees,
    isLoading,
    isLoadingEmployees,
    loadWorkspace,
    resetWorkspaceContext,
    setContextNotice,
    workspace,
  } = workspaceState;
  const [isSwitchingBranch, setIsSwitchingBranch] = useState(false);

  const canAdjust = Boolean(workspace?.branch.canApplyDiscount);
  const canCreateSale = Boolean(workspace?.branch.canCreateSale);
  const canManageCustomers = session.user.permissions.includes('customers.view') &&
    session.user.permissions.includes('customers.manage');
  const defaultWalkIn = !selectedCustomer && Object.values(checkoutTranslations)
    .some((translation) => draft.guestName.trim() === translation.walkInCustomer);
  const hasCustomerIdentity = Boolean(selectedCustomer?.id || draft.guestName.trim() || copy.walkInCustomer);
  const hasDraftData = hasCheckoutDraftData(draft, {
    appointmentId: appointments.selectedAppointmentId,
    hasSelectedCustomer: Boolean(selectedCustomer),
    isDefaultWalkIn: defaultWalkIn,
    lineDiscounts: cart.lineDiscounts,
    lineEmployeeIds: cart.lineEmployeeIds,
    lineOverrides: cart.lineOverrides,
  });
  const customerName = selectedCustomer?.fullName || draft.guestName.trim() || copy.walkInCustomer;
  const selectedAppointment = appointments.selectableAppointments.find(
    (appointment) => appointment.id === appointments.selectedAppointmentId,
  );
  const appointmentFlow = useAppointmentCheckoutFlow({
    accessToken: session.accessToken,
    addItem,
    appointments: appointments.appointments,
    applyCustomerIdentity: customerSelection.applyIdentity,
    beginDetailsRequest: appointments.beginDetailsRequest,
    catalog: catalog.catalog,
    changeQuantity,
    copy,
    defaultWalkIn,
    draft,
    isDetailsRequestCurrent: appointments.isDetailsRequestCurrent,
    reconcileCatalog,
    selectedAppointmentId: appointments.selectedAppointmentId,
    selectedCustomer,
    setCatalog: catalog.setCatalog,
    setContextNotice,
    setError,
    setIsCustomerPanelOpen,
    setIsLoadingAppointmentDetails: appointments.setIsLoadingAppointmentDetails,
    setLineEmployeeIds: cart.setLineEmployeeIds,
    setSelectedAppointmentId: appointments.setSelectedAppointmentId,
  });
  const paymentFlow = useCheckoutPaymentFlow({
    accessToken: session.accessToken,
    appointmentId: appointments.selectedAppointmentId,
    buildSaleRequest,
    copy,
    draft,
    lineDiscounts: cart.lineDiscounts,
    lineEmployeeIds: cart.lineEmployeeIds,
    lineOverrides: cart.lineOverrides,
    quoteFailedMessage: t('quoteFailed'),
    saleFailedMessage: t('saleFailed'),
    selectedCustomerId: selectedCustomer?.id ?? null,
    sessionIdentity,
    setError,
    setIsPaymentOpen,
    setIsPaymentReviewOpen,
    setValidationAttempted,
    validateAdjustments: adjustmentErrors,
    workspace,
  });
  const {
    billTotal,
    completedInvoice,
    digits,
    isCompleting,
    isQuoting,
    paymentDifference,
    paymentTotal,
    quote,
  } = paymentFlow;
  const currency = quote?.totals.currencyCode ?? workspace?.branch.currencyCode ?? '';

  useEffect(() => {
    sale.registerCheckoutSessionAdapter({
      capture: () => ({
        customer: selectedCustomer,
        appointmentId: appointments.selectedAppointmentId,
        lineEmployeeIds: cart.lineEmployeeIds,
        lineDiscounts: cart.lineDiscounts,
        lineOverrides: cart.lineOverrides,
        payments: paymentFlow.payments,
        isSplitPaymentOpen: paymentFlow.isSplitPaymentOpen,
      }),
      restore: (context) => {
        if (context.customer) {
          customerSelection.applyIdentity(
            context.customer.id,
            context.customer.code,
            context.customer.fullName,
            context.customer.mobile,
          );
        } else {
          customerSelection.reset();
        }
        appointments.setSelectedAppointmentId(context.appointmentId);
        cart.setLineEmployeeIds(context.lineEmployeeIds);
        cart.setLineDiscounts(context.lineDiscounts);
        cart.setLineOverrides(context.lineOverrides);
        paymentFlow.restoreHeldPayments(context);
        setError(null);
      },
    });
    return () => sale.registerCheckoutSessionAdapter(null);
  }, [
    appointments.selectedAppointmentId,
    cart.lineDiscounts,
    cart.lineEmployeeIds,
    cart.lineOverrides,
    paymentFlow.isSplitPaymentOpen,
    paymentFlow.payments,
    selectedCustomer,
  ]);

  useEffect(() => {
    resetContextState();
  }, [draft.branchId]);

  useEffect(() => {
    if (session.user.permissions.includes('pos.create_sale')) return;
    setIsPaymentReviewOpen(false);
    setIsPaymentOpen(false);
    paymentFlow.setIsSplitPaymentOpen(false);
  }, [session.user.permissions]);

  useEffect(() => {
    if (!selectedCustomer && (
      !draft.guestName.trim() ||
      (defaultWalkIn && draft.guestName.trim() !== copy.walkInCustomer)
    )) {
      setGuestName(copy.walkInCustomer);
    }
  }, [copy.walkInCustomer, defaultWalkIn, draft.branchId, draft.guestName, selectedCustomer?.id]);

  useEffect(() => {
    function focusCatalogSearch(event: KeyboardEvent) {
      const target = event.target as HTMLElement | null;
      const typing = target?.tagName === 'INPUT' ||
        target?.tagName === 'TEXTAREA' ||
        target?.tagName === 'SELECT' ||
        target?.isContentEditable;
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault();
        searchInputRef.current?.focus();
      } else if (!typing && event.key === '/') {
        event.preventDefault();
        searchInputRef.current?.focus();
      }
    }
    window.addEventListener('keydown', focusCatalogSearch);
    return () => window.removeEventListener('keydown', focusCatalogSearch);
  }, []);

  async function handleBranchChange(branchId: string) {
    if (
      !branchId ||
      Number(branchId) === session.user.currentBranchId ||
      isSwitchingBranch ||
      isCompleting
    ) return;
    if (hasDraftData && !window.confirm(t('switchBranchDraftConfirm'))) return;

    setIsSwitchingBranch(true);
    setError(null);
    try {
      await onSwitchBranch(branchId);
    } catch (caught: unknown) {
      setError(errorMessage(caught, t('switchBranchFailed')));
    } finally {
      setIsSwitchingBranch(false);
    }
  }

  function resetContextState() {
    resetWorkspaceContext();
    customerSelection.reset();
    appointments.resetAppointments();
    cart.resetCartContext();
    setPendingCustomerRequiredItem(null);
    catalog.setCatalogSearchResults(null);
    setIsCustomerPanelOpen(false);
    setIsCartOptionsOpen(false);
  }

  function selectCustomer(customer: PosCustomerSummary) {
    appointments.cancelDetailsRequests();
    customerSelection.select(customer);
    appointments.setSelectedAppointmentId(null);
    setError(null);
    setIsCustomerPanelOpen(false);

    if (pendingCustomerRequiredItem) {
      commitCatalogItem(pendingCustomerRequiredItem);
      setPendingCustomerRequiredItem(null);
    }
  }

  function clearCustomerSelection() {
    const hasBenefitLines = draft.lines.some(
      (line) => line.type === 'MEMBERSHIP' || line.type === 'PACKAGE',
    );
    if (hasBenefitLines) {
      setError(copy.customerRequiredForBenefits);
      return;
    }

    appointments.cancelDetailsRequests();
    appointments.setSelectedAppointmentId(null);
    customerSelection.clear();
  }

  function commitCatalogItem(item: PosCatalogItem) {
    const existingLine = draft.lines.find(
      (line) => line.id === item.id && line.type === item.type,
    );
    const stockMaximum = item.type === 'PRODUCT' && item.trackStock
      ? Math.max(Math.floor(item.availableQuantity), 0)
      : null;
    if (
      stockMaximum != null &&
      (stockMaximum === 0 || Boolean(existingLine && existingLine.quantity >= stockMaximum))
    ) {
      setError(copy.stockLimitReached.replace('{quantity}', String(stockMaximum)));
      return;
    }

    catalog.mergeIntoCatalog([item]);
    setError(null);
    addItem(item);
    catalog.markCatalogItemAdded(item);
  }

  function handleAddCatalogItem(item: PosCatalogItem) {
    if ((item.type === 'MEMBERSHIP' || item.type === 'PACKAGE') && !selectedCustomer) {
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
    commitCatalogItem(item);
  }

  function handleCreatedCustomer(customer: CreatedCustomer) {
    customerSelection.applyIdentity(customer.id, customer.code, customer.fullName, customer.mobile);
    setIsNewCustomerOpen(false);
    setIsCustomerPanelOpen(false);
    setContextNotice(copy.customerCreated);
    if (pendingCustomerRequiredItem) {
      commitCatalogItem(pendingCustomerRequiredItem);
      setPendingCustomerRequiredItem(null);
      setMobileView('catalog');
    } else {
      setMobileView('cart');
    }
  }

  function openAppointmentPicker() {
    setIsCustomerPanelOpen(true);
    setMobileView('cart');
    window.setTimeout(() => appointmentSelectRef.current?.focus(), 0);
  }

  function buildSaleRequest() {
    return buildCheckoutSaleRequest(draft, {
      appointmentId: appointments.selectedAppointmentId || null,
      customerId: selectedCustomer?.id ?? null,
      lineDiscounts: cart.lineDiscounts,
      lineEmployeeIds: cart.lineEmployeeIds,
      lineOverrides: cart.lineOverrides,
      localBusinessDate: workspace?.branch.todayLocalDate ?? null,
      walkInCustomer: copy.walkInCustomer,
    });
  }

  function adjustmentErrors() {
    return checkoutAdjustmentErrors(
      draft,
      cart.lineDiscounts,
      cart.lineOverrides,
      copy,
    );
  }

  function resetSale() {
    reset();
    resetContextState();
    paymentFlow.resetPaymentFlow();
    setValidationAttempted(false);
    setIsPaymentReviewOpen(false);
    setIsPaymentOpen(false);
    setError(null);
    catalog.resetCatalogUi();
    setMobileView('catalog');
  }

  function handleReset() {
    if (!hasDraftData || window.confirm(t('clearDraftConfirm'))) resetSale();
  }

  function openBillOptions() {
    setBillOptionsDraft({ discount: { ...draft.discount }, notes: draft.notes });
    setBillOptionsError(null);
    setIsCartOptionsOpen(true);
  }

  function closeBillOptions() {
    setBillOptionsError(null);
    setIsCartOptionsOpen(false);
  }

  function applyBillOptions() {
    const valueText = billOptionsDraft.discount.valueText.trim();
    const reason = billOptionsDraft.discount.reason.trim();
    if (canAdjust && valueText) {
      const value = Number(valueText);
      if (
        !Number.isFinite(value) ||
        value <= 0 ||
        (billOptionsDraft.discount.calculationMethod === 'PERCENTAGE' && value > 100)
      ) {
        setBillOptionsError(copy.invalidDiscount);
        return;
      }
      if (!reason) {
        setBillOptionsError(copy.reasonRequired);
        return;
      }
    }

    if (canAdjust) {
      setDiscount({
        ...billOptionsDraft.discount,
        valueText,
        reason: valueText ? reason : '',
      });
    }
    setNotes(billOptionsDraft.notes.trim());
    setBillOptionsError(null);
    setIsCartOptionsOpen(false);
  }

  function handleLogout() {
    if (hasDraftData && !window.confirm(t('logoutDraftConfirm'))) return;
    onLogout();
  }

  function changeLineQuantity(item: PosCatalogItem, next: number) {
    if (!Number.isFinite(next)) return;
    if (next <= 0) {
      cart.removeCartLine(item.id);
      return;
    }

    const stockMaximum = item.type === 'PRODUCT' && item.trackStock
      ? Math.max(Math.floor(item.availableQuantity), 0)
      : null;
    if (stockMaximum === 0) {
      cart.removeCartLine(item.id);
      setError(copy.stockLimitReached.replace('{quantity}', '0'));
      return;
    }
    if (stockMaximum != null && next > stockMaximum) {
      changeQuantity(item.id, stockMaximum);
      setError(copy.stockLimitReached.replace('{quantity}', String(stockMaximum)));
      return;
    }

    setError(null);
    changeQuantity(item.id, next);
  }

  function toggleCustomerPanel() {
    if (isCustomerPanelOpen) setPendingCustomerRequiredItem(null);
    setIsCustomerPanelOpen((current) => !current);
  }

  return {
    appointments,
    billOptions: {
      apply: applyBillOptions,
      close: closeBillOptions,
      draft: billOptionsDraft,
      error: billOptionsError,
      isOpen: isCartOptionsOpen,
      open: openBillOptions,
      setDraft: setBillOptionsDraft,
      setError: setBillOptionsError,
    },
    canAdjust,
    canCreateSale,
    canManageCustomers,
    cart,
    catalog: {
      ...catalog,
      addItem: handleAddCatalogItem,
    },
    completedInvoice,
    copy,
    customer: {
      contextNotice,
      customerName,
      customerSearch: customerSelection.search,
      customerSearchError: customerSelection.searchError,
      customerResults: customerSelection.results,
      handleCreatedCustomer,
      hasCustomerIdentity,
      isNewCustomerOpen,
      isOpen: isCustomerPanelOpen,
      isSearchingCustomers: customerSelection.isSearching,
      openAppointmentPicker,
      selectedCustomer,
      setCustomerSearch: customerSelection.setSearch,
      setIsNewCustomerOpen,
      setPendingCustomerRequiredItem,
      clearSelection: clearCustomerSelection,
      select: selectCustomer,
      toggle: toggleCustomerPanel,
    },
    draft,
    employees,
    error,
    hasDraftData,
    isCompleting,
    isLoading,
    isLoadingEmployees,
    isOnline,
    isQuoting,
    isSwitchingBranch,
    mobileView,
    payment: {
      add: paymentFlow.addPayment,
      billTotal,
      close: () => setIsPaymentOpen(false),
      confirm: paymentFlow.completeSale,
      difference: paymentDifference,
      error: paymentFlow.paymentError,
      isOpen: isPaymentOpen,
      isReviewOpen: isPaymentReviewOpen,
      method: paymentFlow.paymentMethod,
      open: () => setIsPaymentOpen(true),
      requestReview: paymentFlow.requestPaymentReview,
      reviewBack: () => setIsPaymentReviewOpen(false),
      setSplitOpen: paymentFlow.setIsSplitPaymentOpen,
      splitOpen: paymentFlow.isSplitPaymentOpen,
      total: paymentTotal,
      update: paymentFlow.updatePayment,
      updateAmount: paymentFlow.updatePaymentAmount,
      useRemaining: (key: string) => paymentFlow.useRemaining(key, billTotal, digits),
      payments: paymentFlow.payments,
      remove: paymentFlow.removePayment,
    },
    quote,
    refs: {
      appointmentSelectRef,
      billOptionsDialogRef,
      billOptionsLauncherRef,
      searchInputRef,
    },
    resetSale,
    shell: {
      changeBranch: handleBranchChange,
      logout: handleLogout,
      openInvoices: onOpenInvoices,
      openTools: onOpenTools,
      setMobileView,
    },
    totals: {
      billTotal,
      currency,
      digits,
      paymentDifference,
      paymentTotal,
    },
    validationAttempted,
    workspace,
    actions: {
      changeLineQuantity,
      handleReset,
      loadWorkspace,
      selectAppointment: appointmentFlow.selectAppointment,
    },
    selectedAppointment,
  };
}

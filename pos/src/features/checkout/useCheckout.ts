import { useEffect, useRef, useState } from 'react';
import { checkoutTranslations } from '../../core/i18n';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import type { PosToolTab } from '../../shared/types/posOperations';
import { posItemKey } from '../../shared/utils/itemTypes';
import { useAppointments } from '../appointments/useAppointments';
import { useAppointmentCheckoutFlow } from '../appointments/useAppointmentCheckoutFlow';
import { useCart } from '../cart/useCart';
import { useCatalog } from '../catalog/useCatalog';
import { useCustomerSelection } from '../customers/useCustomerSelection';
import { usePosSale } from '../sale/PosSaleProvider';
import { createCheckoutBillOptionsActions } from './checkoutBillOptionsActions';
import {
  APPOINTMENT_SERVICE_LOCK_MESSAGE,
  createCheckoutCatalogActions,
} from './checkoutCatalogActions';
import { createCheckoutCustomerActions } from './checkoutCustomerActions';
import { hasCheckoutDraftData } from './checkoutDerivedState';
import { buildCheckoutSaleRequest, checkoutAdjustmentErrors } from './checkoutSale';
import { useCheckoutHeldSession } from './useCheckoutHeldSession';
import { useCheckoutPaymentFlow } from './useCheckoutPaymentFlow';
import { useCheckoutShellActions } from './useCheckoutShellActions';
import { useCheckoutUiState } from './useCheckoutUiState';
import { useCheckoutWorkspace } from './useCheckoutWorkspace';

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
export function useCheckout({
  session,
  onLogout,
  onOpenInvoices,
  onOpenTools,
  onSwitchBranch,
}: UseCheckoutOptions) {
  const { locale, t } = usePosLocale();
  const copy = checkoutTranslations[locale];
  const sessionBranchId = session.user.currentBranchId || session.user.defaultBranchId;
  const posNo =
    session.user.branches.find((branch) => branch.branchId === sessionBranchId)?.posNo ?? 1;
  const sessionIdentity = `${session.user.salonId}:${session.user.userId}:${sessionBranchId}:${posNo}`;

  const sale = usePosSale();
  const activeCheckoutBranchRef = useRef(sale.draft.branchId);
  const {
    draft,
    isHydrated: isDraftHydrated,
    isCheckoutContextReady,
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
    appointmentSelectRef,
    billOptionsDialogRef,
    billOptionsDraft,
    billOptionsError,
    billOptionsLauncherRef,
    isCartOptionsOpen,
    isCustomerPanelOpen,
    isNewCustomerOpen,
    isOnline,
    isPaymentOpen,
    isPaymentReviewOpen,
    mobileView,
    pendingCustomerRequiredItem,
    searchInputRef,
    setBillOptionsDraft,
    setBillOptionsError,
    setIsCartOptionsOpen,
    setIsCustomerPanelOpen,
    setIsNewCustomerOpen,
    setIsPaymentOpen,
    setIsPaymentReviewOpen,
    setMobileView,
    setPendingCustomerRequiredItem,
    setValidationAttempted,
    validationAttempted,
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
    setContextNotice,
    workspace,
  } = workspaceState;

  const canAdjust = Boolean(workspace?.branch.canApplyDiscount);
  const canCreateSale = Boolean(workspace?.branch.canCreateSale && isDraftHydrated);
  const canManageCustomers =
    session.user.permissions.includes('customers.view') &&
    session.user.permissions.includes('customers.manage');
  const defaultWalkIn =
    !selectedCustomer &&
    Object.values(checkoutTranslations).some(
      (translation) => draft.guestName.trim() === translation.walkInCustomer,
    );
  const hasCustomerIdentity = Boolean(selectedCustomer?.id || draft.guestName.trim());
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

  const catalogActions = createCheckoutCatalogActions({
    addItem,
    canManageCustomers,
    changeQuantity,
    copy,
    draftLines: draft.lines,
    hasAppointment: appointments.selectedAppointmentId !== null,
    hasSelectedCustomer: Boolean(selectedCustomer),
    markCatalogItemAdded: catalog.markCatalogItemAdded,
    mergeIntoCatalog: catalog.mergeIntoCatalog,
    removeCartLine: cart.removeCartLine,
    setError,
    setIsCustomerPanelOpen,
    setIsNewCustomerOpen,
    setMobileView,
    setPendingCustomerRequiredItem,
    setLineEmployee: cart.setLineEmployee,
  });
  const customerActions = createCheckoutCustomerActions({
    applyIdentity: customerSelection.applyIdentity,
    cancelAppointmentDetails: appointments.cancelDetailsRequests,
    clearCustomer: customerSelection.clear,
    commitPendingItem: catalogActions.commit,
    copy,
    draftLines: draft.lines,
    isCustomerPanelOpen,
    pendingItem: pendingCustomerRequiredItem,
    selectCustomerIdentity: customerSelection.select,
    setContextNotice,
    setError,
    setIsCustomerPanelOpen,
    setIsNewCustomerOpen,
    setMobileView,
    setPendingItem: setPendingCustomerRequiredItem,
    setSelectedAppointmentId: appointments.setSelectedAppointmentId,
  });
  const billOptionsActions = createCheckoutBillOptionsActions({
    canAdjust,
    copy,
    currentDiscount: draft.discount,
    currentNotes: draft.notes,
    draft: billOptionsDraft,
    setDiscount,
    setDraft: setBillOptionsDraft,
    setError: setBillOptionsError,
    setNotes,
    setOpen: setIsCartOptionsOpen,
  });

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
    isDraftHydrated,
    isCheckoutContextReady,
    heldBillId: sale.heldBillOrigin?.id ?? null,
    heldBillVersionNumber: sale.heldBillOrigin?.versionNumber ?? null,
    lineDiscounts: cart.lineDiscounts,
    lineEmployeeIds: cart.lineEmployeeIds,
    lineOverrides: cart.lineOverrides,
    onSaleCommitted: reset,
    quoteFailedMessage: t('quoteFailed'),
    saleFailedMessage: t('saleFailed'),
    selectedCustomerId: selectedCustomer?.id ?? null,
    sessionIdentity,
    userId: session.user.userId,
    posNo,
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
    isCompletionLocked,
    isCompletionUncertain,
    isQuoting,
    paymentDifference,
    paymentTotal,
    quote,
  } = paymentFlow;
  const currency = quote?.totals.currencyCode ?? workspace?.branch.currencyCode ?? '';
  const shellActions = useCheckoutShellActions({
    currentBranchId: draft.branchId,
    hasDraftData,
    isCompletionLocked: paymentFlow.isCompletionLocked,
    persistDraft: sale.persistNow,
    onLogout,
    onSwitchBranch,
    setError,
    switchBranchDraftConfirm: t('switchBranchDraftConfirm'),
    switchBranchFailed: t('switchBranchFailed'),
  });

  useCheckoutHeldSession({
    appointmentId: appointments.selectedAppointmentId,
    applyCustomerIdentity: customerSelection.applyIdentity,
    isSplitPaymentOpen: paymentFlow.isSplitPaymentOpen,
    getInvoiceReservationKey: paymentFlow.getInvoiceReservationKey,
    reservationOwnerUserId: session.user.userId,
    reservationPosNo: posNo,
    lineDiscounts: cart.lineDiscounts,
    lineEmployeeIds: cart.lineEmployeeIds,
    lineOverrides: cart.lineOverrides,
    payments: paymentFlow.payments,
    registerAdapter: sale.registerCheckoutSessionAdapter,
    resetCheckoutContext,
    resetCustomer: customerSelection.reset,
    restorePayments: paymentFlow.restoreHeldPayments,
    restoreReservation: paymentFlow.restoreHeldReservation,
    selectedCustomer,
    setAppointmentId: appointments.setSelectedAppointmentId,
    setError,
    setLineDiscounts: cart.setLineDiscounts,
    setLineEmployeeIds: cart.setLineEmployeeIds,
    setLineOverrides: cart.setLineOverrides,
  });

  useEffect(() => {
    if (activeCheckoutBranchRef.current === draft.branchId) return;
    activeCheckoutBranchRef.current = draft.branchId;
    resetCheckoutContext();
  }, [draft.branchId]);

  useEffect(() => {
    if (workspace?.branch.appointmentsEnabled === false) {
      appointments.cancelDetailsRequests();
      appointments.setSelectedAppointmentId(null);
    }
  }, [workspace?.branch.appointmentsEnabled]);

  useEffect(() => {
    if (session.user.permissions.includes('pos.create_sale')) return;
    setIsPaymentReviewOpen(false);
    setIsPaymentOpen(false);
    paymentFlow.setIsSplitPaymentOpen(false);
  }, [session.user.permissions]);

  useEffect(() => {
    if (
      !selectedCustomer &&
      (!draft.guestName.trim() || (defaultWalkIn && draft.guestName.trim() !== copy.walkInCustomer))
    ) {
      setGuestName(copy.walkInCustomer);
    }
  }, [copy.walkInCustomer, defaultWalkIn, draft.branchId, draft.guestName, selectedCustomer?.id]);

  useEffect(() => {
    function focusCatalogSearch(event: KeyboardEvent) {
      if (isCompletionLocked || isPaymentOpen || isCartOptionsOpen || isNewCustomerOpen) return;

      const target = event.target as HTMLElement | null;
      const typing =
        target?.tagName === 'INPUT' ||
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
  }, [isCartOptionsOpen, isCompletionLocked, isNewCustomerOpen, isPaymentOpen, searchInputRef]);

  function resetCheckoutContext(preserveInvoiceReservation = false) {
    customerSelection.reset();
    appointments.cancelDetailsRequests();
    appointments.setSelectedAppointmentId(null);
    cart.resetCartContext();
    paymentFlow.resetPaymentFlow(preserveInvoiceReservation);
    setPendingCustomerRequiredItem(null);
    catalog.setCatalogSearchResults(null);
    setIsCustomerPanelOpen(false);
    setIsNewCustomerOpen(false);
    setIsCartOptionsOpen(false);
    setContextNotice(null);
    setValidationAttempted(false);
    setError(null);
  }

  function openAppointmentPicker() {
    if (isCompletionLocked || !workspace?.branch.appointmentsEnabled) return;
    setIsCustomerPanelOpen(true);
    setMobileView('cart');
    window.setTimeout(() => appointmentSelectRef.current?.focus(), 0);
  }

  function buildSaleRequest() {
    return buildCheckoutSaleRequest(draft, {
      appointmentId: workspace?.branch.appointmentsEnabled
        ? appointments.selectedAppointmentId || null
        : null,
      customerId: selectedCustomer?.id ?? null,
      lineDiscounts: cart.lineDiscounts,
      lineEmployeeIds: cart.lineEmployeeIds,
      lineOverrides: cart.lineOverrides,
      localBusinessDate: workspace?.branch.todayLocalDate ?? null,
      walkInCustomer: copy.walkInCustomer,
    });
  }

  function adjustmentErrors() {
    return checkoutAdjustmentErrors(draft, cart.lineDiscounts, cart.lineOverrides, copy);
  }

  function setLineEmployee(lineKey: string, employeeId: number | null) {
    if (isCompletionLocked) return;
    const line = draft.lines.find((item) => posItemKey(item) === lineKey);
    if (appointments.selectedAppointmentId !== null && line?.type === 'SERVICE') {
      setError(APPOINTMENT_SERVICE_LOCK_MESSAGE);
      return;
    }
    setError(null);
    cart.setLineEmployee(lineKey, employeeId);
  }

  function resetSale() {
    if (isCompletionLocked) return;
    reset(true);
    catalog.resetCatalogUi();
    setMobileView('catalog');
  }

  function handleReset() {
    if (isCompletionLocked) return;
    if (!hasDraftData || window.confirm(t('clearDraftConfirm'))) resetSale();
  }

  return {
    appointments,
    billOptions: {
      apply: billOptionsActions.apply,
      close: billOptionsActions.close,
      draft: billOptionsDraft,
      error: billOptionsError,
      isOpen: isCartOptionsOpen,
      open: billOptionsActions.open,
      setDraft: setBillOptionsDraft,
      setError: setBillOptionsError,
    },
    canAdjust,
    canCreateSale,
    canManageCustomers,
    cart: {
      ...cart,
      removeCartLine: catalogActions.removeLine,
      setLineEmployee,
    },
    catalog: {
      ...catalog,
      addItem: catalogActions.add,
    },
    completedInvoice,
    copy,
    customer: {
      contextNotice,
      customerName,
      customerSearch: customerSelection.search,
      customerSearchError: customerSelection.searchError,
      customerResults: customerSelection.results,
      handleCreatedCustomer: customerActions.created,
      hasCustomerIdentity,
      isNewCustomerOpen,
      isOpen: isCustomerPanelOpen,
      isSearchingCustomers: customerSelection.isSearching,
      openAppointmentPicker,
      selectedCustomer,
      setCustomerSearch: customerSelection.setSearch,
      setIsNewCustomerOpen,
      setPendingCustomerRequiredItem,
      clearSelection: customerActions.clear,
      select: customerActions.select,
      toggle: customerActions.toggle,
    },
    draft,
    employees,
    error,
    hasDraftData,
    isCompleting,
    isCompletionLocked,
    isCompletionUncertain,
    isLoading,
    isLoadingEmployees,
    isOnline,
    isQuoting,
    invoiceNumber: paymentFlow.invoiceNumber,
    isSwitchingBranch: shellActions.isSwitchingBranch,
    mobileView,
    payment: {
      add: paymentFlow.addPayment,
      allPaymentsValid: paymentFlow.allPaymentsValid,
      billTotal,
      close: () => {
        if (!isCompletionLocked) setIsPaymentOpen(false);
      },
      confirm: paymentFlow.completeSale,
      difference: paymentDifference,
      error: paymentFlow.paymentError,
      isLocked: isCompletionLocked,
      isOpen: isPaymentOpen,
      invoiceNumber: paymentFlow.invoiceNumber,
      invoiceReservationError: paymentFlow.invoiceReservationError,
      isReviewOpen: isPaymentReviewOpen,
      method: paymentFlow.paymentMethod,
      open: () => {
        if (!isCompletionLocked) setIsPaymentOpen(true);
      },
      requestReview: paymentFlow.requestPaymentReview,
      retryInvoiceReservation: paymentFlow.retryInvoiceReservation,
      reviewBack: () => {
        if (!isCompletionLocked) setIsPaymentReviewOpen(false);
      },
      setSplitOpen: paymentFlow.setIsSplitPaymentOpen,
      selectSingleMethod: paymentFlow.selectSinglePayment,
      toggleSplit: paymentFlow.toggleSplitPayment,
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
      changeBranch: shellActions.changeBranch,
      logout: shellActions.logout,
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
      changeLineQuantity: catalogActions.changeLineQuantity,
      handleReset,
      loadWorkspace,
      selectAppointment: appointmentFlow.selectAppointment,
    },
    selectedAppointment,
  };
}

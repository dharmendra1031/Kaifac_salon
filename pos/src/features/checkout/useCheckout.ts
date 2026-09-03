import { useEffect, useRef, useState } from 'react';
import { checkoutTranslations } from '../../core/i18n';
import { usePosLocale } from '../../core/locale';
import { OPEN_POS_TOOLS_EVENT } from '../../core/posEvents';
import type {
  PosCatalogItem,
  PosCustomerSummary,
  PosEmployeeSummary,
  PosInvoice,
  PosSaleQuote,
  PosSession,
  PosWorkspace,
} from '../../core/types';
import { useAppointments } from '../appointments/useAppointments';
import { useCart } from '../cart/useCart';
import { useCatalog } from '../catalog/useCatalog';
import type { CreatedCustomer } from '../customers/NewCustomerModal';
import { usePayments } from '../payments/usePayments';
import { usePosSale } from '../sale/PosSaleProvider';
import {
  loadCheckoutAppointment,
  loadCheckoutAppointments,
  loadCheckoutEmployees,
  loadCheckoutWorkspace,
  postCheckoutSale,
  requestCheckoutQuote,
  searchCheckoutCatalog,
  searchCheckoutCustomers,
} from './checkoutApi';
import {
  buildCheckoutSaleRequest,
  checkoutAdjustmentErrors,
} from './checkoutSale';
import type {
  BillOptionsDraft,
  MobileView,
  PaymentDraft,
  SelectedCustomer,
} from './checkoutTypes';
import {
  createKey,
  errorMessage,
  mergeCatalogItems,
  roundCurrency,
  safeNumber,
} from './checkoutUtils';

export interface UseCheckoutOptions {
  session: PosSession;
  onLogout: () => void;
  onSwitchBranch: (branchId: string) => Promise<void>;
}

/**
 * Checkout screen coordinator.
 *
 * Feature-local state lives in feature hooks. HTTP details live in checkoutApi.
 * Sale request/validation rules live in checkoutSale. Keep this hook focused on
 * coordination between those pieces and the active session.
 */
export function useCheckout({ session, onLogout, onSwitchBranch }: UseCheckoutOptions) {
  const { locale, t } = usePosLocale();
  const copy = checkoutTranslations[locale];

  const searchInputRef = useRef<HTMLInputElement>(null);
  const appointmentSelectRef = useRef<HTMLSelectElement>(null);
  const billOptionsLauncherRef = useRef<HTMLButtonElement>(null);
  const billOptionsDialogRef = useRef<HTMLElement>(null);
  const workspaceRequestSequenceRef = useRef(0);
  const contextOptionsRequestSequenceRef = useRef(0);
  const quoteRequestSequenceRef = useRef(0);
  const saleIdempotencyKeyRef = useRef<string | null>(null);

  const sessionIdentity = `${session.user.salonId}:${session.user.userId}:${session.user.currentBranchId}:${session.accessToken}`;
  const sessionIdentityRef = useRef(sessionIdentity);
  sessionIdentityRef.current = sessionIdentity;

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

  const catalog = useCatalog({
    accessToken: session.accessToken,
    branchId: draft.branchId,
    locale,
  });
  const cart = useCart(draft.lines, sale.removeItem);
  const appointments = useAppointments();
  const payments = usePayments();

  const [workspace, setWorkspace] = useState<PosWorkspace | null>(null);
  const [quote, setQuote] = useState<PosSaleQuote | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isQuoting, setIsQuoting] = useState(false);
  const [isCompleting, setIsCompleting] = useState(false);
  const [isSwitchingBranch, setIsSwitchingBranch] = useState(false);
  const [validationAttempted, setValidationAttempted] = useState(false);
  const [isPaymentReviewOpen, setIsPaymentReviewOpen] = useState(false);
  const [isCustomerPanelOpen, setIsCustomerPanelOpen] = useState(false);
  const [isCartOptionsOpen, setIsCartOptionsOpen] = useState(false);
  const [billOptionsDraft, setBillOptionsDraft] = useState<BillOptionsDraft>(() => ({
    discount: { ...draft.discount },
    notes: draft.notes,
  }));
  const [billOptionsError, setBillOptionsError] = useState<string | null>(null);
  const [isPaymentOpen, setIsPaymentOpen] = useState(false);
  const [mobileView, setMobileView] = useState<MobileView>('catalog');
  const [error, setError] = useState<string | null>(null);
  const [completedInvoice, setCompletedInvoice] = useState<PosInvoice | null>(null);

  const [customerSearch, setCustomerSearch] = useState('');
  const [customerResults, setCustomerResults] = useState<PosCustomerSummary[]>([]);
  const [selectedCustomer, setSelectedCustomer] = useState<SelectedCustomer | null>(null);
  const [employees, setEmployees] = useState<PosEmployeeSummary[]>([]);
  const [isLoadingEmployees, setIsLoadingEmployees] = useState(false);
  const [isSearchingCustomers, setIsSearchingCustomers] = useState(false);
  const [customerSearchError, setCustomerSearchError] = useState<string | null>(null);
  const [contextNotice, setContextNotice] = useState<string | null>(null);
  const [isNewCustomerOpen, setIsNewCustomerOpen] = useState(false);
  const [isOnline, setIsOnline] = useState(() => navigator.onLine);
  const [pendingCustomerRequiredItem, setPendingCustomerRequiredItem] = useState<PosCatalogItem | null>(null);

  const currency = quote?.totals.currencyCode ?? workspace?.branch.currencyCode ?? '';
  const digits = quote?.totals.currencyDecimalDigits ?? workspace?.branch.currencyDecimalDigits ?? 2;
  const canAdjust = Boolean(workspace?.branch.canApplyDiscount);
  const canCreateSale = Boolean(workspace?.branch.canCreateSale);
  const canManageCustomers = session.user.permissions.includes('customers.view') &&
    session.user.permissions.includes('customers.manage');
  const defaultWalkIn = !selectedCustomer && Object.values(checkoutTranslations)
    .some((translation) => draft.guestName.trim() === translation.walkInCustomer);
  const hasCustomerIdentity = Boolean(selectedCustomer?.id || draft.guestName.trim() || copy.walkInCustomer);
  const hasLineAdjustments = Object.values(cart.lineDiscounts).some((item) => item.valueText.trim()) ||
    Object.values(cart.lineOverrides).some((item) => item.priceText.trim());
  const hasDraftData = Boolean(
    draft.lines.length ||
    (!defaultWalkIn && draft.guestName.trim()) ||
    draft.guestMobile.trim() ||
    draft.notes.trim() ||
    draft.discount.valueText.trim() ||
    selectedCustomer ||
    appointments.selectedAppointmentId ||
    Object.values(cart.lineEmployeeIds).some(Boolean) ||
    hasLineAdjustments,
  );
  const paymentTotal = roundCurrency(payments.paymentRawTotal, digits);
  const billTotal = quote?.totals.grandTotalAmount ?? 0;
  const paymentDifference = roundCurrency(billTotal - paymentTotal, digits);
  const customerName = selectedCustomer?.fullName || draft.guestName.trim() || copy.walkInCustomer;
  const selectedAppointment = appointments.selectableAppointments.find(
    (appointment) => appointment.id === appointments.selectedAppointmentId,
  );

  useEffect(() => {
    resetContextState();
  }, [draft.branchId]);

  useEffect(() => {
    const controller = new AbortController();
    void loadWorkspace(controller.signal);
    return () => controller.abort();
  }, [draft.branchId, session.accessToken, session.user.permissions]);

  useEffect(() => {
    if (session.user.permissions.includes('pos.create_sale')) return;
    setIsPaymentReviewOpen(false);
    setIsPaymentOpen(false);
    payments.setIsSplitPaymentOpen(false);
  }, [session.user.permissions]);

  useEffect(() => {
    const updateOnlineState = () => setIsOnline(navigator.onLine);
    window.addEventListener('online', updateOnlineState);
    window.addEventListener('offline', updateOnlineState);
    return () => {
      window.removeEventListener('online', updateOnlineState);
      window.removeEventListener('offline', updateOnlineState);
    };
  }, []);

  useEffect(() => {
    if (!isCartOptionsOpen) return;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    const frame = window.requestAnimationFrame(() => {
      const firstField = billOptionsDialogRef.current?.querySelector<HTMLElement>(
        'select:not(:disabled), input:not(:disabled), textarea:not(:disabled)',
      );
      (firstField ?? billOptionsDialogRef.current)?.focus();
    });
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        setBillOptionsError(null);
        setIsCartOptionsOpen(false);
        return;
      }
      if (event.key !== 'Tab' || !billOptionsDialogRef.current) return;
      const focusable = Array.from(billOptionsDialogRef.current.querySelectorAll<HTMLElement>(
        'button:not(:disabled), select:not(:disabled), input:not(:disabled), textarea:not(:disabled), [tabindex]:not([tabindex="-1"])',
      ));
      if (focusable.length === 0) return;
      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };
    document.addEventListener('keydown', handleKeyDown);
    return () => {
      window.cancelAnimationFrame(frame);
      document.removeEventListener('keydown', handleKeyDown);
      document.body.style.overflow = previousOverflow;
      billOptionsLauncherRef.current?.focus();
    };
  }, [isCartOptionsOpen]);

  useEffect(() => {
    if (!selectedCustomer && (
      !draft.guestName.trim() ||
      (defaultWalkIn && draft.guestName.trim() !== copy.walkInCustomer)
    )) {
      setGuestName(copy.walkInCustomer);
    }
  }, [copy.walkInCustomer, defaultWalkIn, draft.branchId, draft.guestName, selectedCustomer?.id]);

  useEffect(() => {
    quoteRequestSequenceRef.current += 1;
    setIsQuoting(false);
    setQuote(null);
    payments.resetPayments();
    setIsPaymentReviewOpen(false);
    setIsPaymentOpen(false);
    saleIdempotencyKeyRef.current = null;

    if (!workspace || draft.lines.length === 0 || !hasCustomerIdentity) return;
    if (adjustmentErrors().length > 0) return;
    const timer = window.setTimeout(() => void calculateQuote(true), 220);
    return () => window.clearTimeout(timer);
  }, [
    workspace,
    draft,
    selectedCustomer?.id,
    appointments.selectedAppointmentId,
    cart.lineEmployeeIds,
    cart.lineDiscounts,
    cart.lineOverrides,
  ]);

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

  useEffect(() => {
    const query = customerSearch.trim();
    if (query.length < 2) {
      setCustomerResults([]);
      setCustomerSearchError(null);
      setIsSearchingCustomers(false);
      return;
    }
    const controller = new AbortController();
    const timer = window.setTimeout(() => void searchCustomers(query, controller.signal), 300);
    return () => {
      window.clearTimeout(timer);
      controller.abort();
    };
  }, [customerSearch, session.accessToken]);

  async function loadWorkspace(signal?: AbortSignal) {
    const requestSequence = ++workspaceRequestSequenceRef.current;
    const contextRequestSequence = ++contextOptionsRequestSequenceRef.current;
    setIsLoading(true);
    setError(null);

    try {
      const result = await loadCheckoutWorkspace(session.accessToken, draft.branchId, signal);
      if (signal?.aborted || requestSequence !== workspaceRequestSequenceRef.current) return;

      setWorkspace(result.workspace);
      catalog.setCatalog((current) => mergeCatalogItems(
        result.catalog,
        draft.lines.length
          ? current.filter((item) => draft.lines.some((line) => line.id === item.id && line.type === item.type))
          : [],
      ));
      catalog.setCatalogSearchResults(null);

      const refreshedCatalog = mergeCatalogItems(result.catalog, draft.lines);
      reconcileCatalog(refreshedCatalog);
      void loadContextOptions(result.workspace, contextRequestSequence, signal);
    } catch (caught: unknown) {
      if (signal?.aborted || requestSequence !== workspaceRequestSequenceRef.current) return;
      setWorkspace(null);
      catalog.setCatalog([]);
      catalog.setCatalogSearchResults(null);
      setError(errorMessage(caught, t('catalogLoadFailed')));
    } finally {
      if (!signal?.aborted && requestSequence === workspaceRequestSequenceRef.current) {
        setIsLoading(false);
      }
    }
  }

  async function loadContextOptions(
    result: PosWorkspace,
    requestSequence: number,
    signal?: AbortSignal,
  ) {
    appointments.setIsLoadingAppointments(true);
    setIsLoadingEmployees(true);
    setContextNotice(null);

    const [appointmentResult, employeeResult] = await Promise.allSettled([
      loadCheckoutAppointments(
        session.accessToken,
        result.branch.id,
        result.branch.todayLocalDate,
        signal,
      ),
      loadCheckoutEmployees(session.accessToken, result.branch.id, signal),
    ]);

    if (signal?.aborted || requestSequence !== contextOptionsRequestSequenceRef.current) return;

    const notices: string[] = [];
    if (appointmentResult.status === 'fulfilled') {
      appointments.setAppointments(
        [...appointmentResult.value.items].sort((a, b) => a.localStartTime.localeCompare(b.localStartTime)),
      );
    } else {
      appointments.setAppointments([]);
      notices.push(copy.appointmentLoadFailed);
    }

    if (employeeResult.status === 'fulfilled') {
      setEmployees(employeeResult.value.filter((employee) => employee.isActive));
    } else {
      setEmployees([]);
      notices.push(copy.employeeLoadFailed);
    }

    setContextNotice(notices.join(' ') || null);
    appointments.setIsLoadingAppointments(false);
    setIsLoadingEmployees(false);
  }

  async function searchCustomers(query: string, signal: AbortSignal) {
    setIsSearchingCustomers(true);
    setCustomerSearchError(null);
    try {
      const result = await searchCheckoutCustomers(session.accessToken, query, signal);
      if (!signal.aborted) {
        setCustomerResults(result.items.filter((customer) => customer.isActive));
      }
    } catch (caught: unknown) {
      if (signal.aborted) return;
      setCustomerResults([]);
      setCustomerSearchError(errorMessage(caught, copy.customerSearchFailed));
    } finally {
      if (!signal.aborted) setIsSearchingCustomers(false);
    }
  }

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
    contextOptionsRequestSequenceRef.current += 1;
    setSelectedCustomer(null);
    setCustomerSearch('');
    setCustomerResults([]);
    appointments.resetAppointments();
    setEmployees([]);
    cart.resetCartContext();
    setCustomerSearchError(null);
    setContextNotice(null);
    setPendingCustomerRequiredItem(null);
    catalog.setCatalogSearchResults(null);
    setIsCustomerPanelOpen(false);
    setIsCartOptionsOpen(false);
  }

  function selectCustomer(customer: PosCustomerSummary) {
    appointments.cancelDetailsRequests();
    setSelectedCustomer({
      id: customer.id,
      code: customer.code,
      fullName: customer.fullName,
      mobile: customer.mobile,
    });
    appointments.setSelectedAppointmentId(null);
    setCustomerSearch('');
    setCustomerResults([]);
    setGuestName(customer.fullName);
    setGuestMobile(customer.mobile);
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
    setSelectedCustomer(null);
    appointments.setSelectedAppointmentId(null);
    setCustomerSearch('');
    setCustomerResults([]);
    setGuestName(copy.walkInCustomer);
    setGuestMobile('');
  }

  async function selectAppointment(appointmentId: string) {
    const requestSequence = appointments.beginDetailsRequest();
    setContextNotice(null);
    if (!appointmentId) {
      appointments.setSelectedAppointmentId(null);
      return;
    }

    const previousAppointmentId = appointments.selectedAppointmentId;
    const numericAppointmentId = Number(appointmentId);
    const summary = appointments.appointments.find((item) => item.id === numericAppointmentId);
    const normalizedGuestMobile = draft.guestMobile.trim();
    const isDifferentCustomer = summary && (
      selectedCustomer
        ? selectedCustomer.id !== summary.customerId
        : !defaultWalkIn && Boolean(
            (normalizedGuestMobile && normalizedGuestMobile !== (summary.customerMobile ?? '').trim()) ||
            (draft.guestName.trim() && draft.guestName.trim() !== summary.customerDisplayName.trim())
          )
    );

    if (isDifferentCustomer) {
      const hasBenefitLines = draft.lines.some(
        (line) => line.type === 'MEMBERSHIP' || line.type === 'PACKAGE',
      );
      if (hasBenefitLines) {
        setError(copy.appointmentCustomerConflict);
        return;
      }
      const confirmation = copy.appointmentCustomerChangeConfirm.replace(
        '{customer}',
        summary.customerDisplayName,
      );
      if (!window.confirm(confirmation)) return;
    }

    appointments.setSelectedAppointmentId(numericAppointmentId);
    appointments.setIsLoadingAppointmentDetails(true);
    try {
      const details = await loadCheckoutAppointment(session.accessToken, appointmentId);
      if (!appointments.isDetailsRequestCurrent(requestSequence)) return;

      const missingServices = details.services.filter((service) =>
        !catalog.catalog.some(
          (candidate) => candidate.type === 'SERVICE' && candidate.id === service.serviceId,
        ),
      );
      const missingResults = missingServices.length === 0
        ? []
        : await Promise.all(missingServices.map((service) =>
            searchCheckoutCatalog(session.accessToken, details.branchId, service.serviceCode)));
      if (!appointments.isDetailsRequestCurrent(requestSequence)) return;

      const resolvedMissing = missingResults.flat().filter((item) =>
        item.type === 'SERVICE' && details.services.some((service) => service.serviceId === item.id),
      );
      const unresolvedService = missingServices.find((service) =>
        !resolvedMissing.some((item) => item.id === service.serviceId),
      );
      if (unresolvedService) {
        throw new Error(`${copy.appointmentDetailsFailed} (${unresolvedService.serviceCode})`);
      }

      const appointmentCatalog = mergeCatalogItems(catalog.catalog, resolvedMissing);
      if (appointmentCatalog.length !== catalog.catalog.length) {
        catalog.setCatalog(appointmentCatalog);
        reconcileCatalog(appointmentCatalog);
      }

      applyCustomerIdentity(
        details.customerId,
        details.customerCode ?? '',
        details.customerDisplayName,
        details.customerMobile,
      );
      details.services.forEach((service) => {
        const item = appointmentCatalog.find(
          (candidate) => candidate.type === 'SERVICE' && candidate.id === service.serviceId,
        );
        if (!item) return;
        const existingLine = draft.lines.find(
          (line) => line.type === 'SERVICE' && line.id === item.id,
        );
        if (!existingLine) addItem(item);
        changeQuantity(item.id, Math.max(existingLine?.quantity ?? 1, service.quantity));
      });
      cart.setLineEmployeeIds((current) => {
        const next = { ...current };
        details.services.forEach((service) => {
          const primary = service.employees.find((employee) => employee.isPrimary) ?? service.employees[0];
          if (primary && !next[service.serviceId]) next[service.serviceId] = primary.employeeId;
        });
        return next;
      });
      setError(null);
      setContextNotice(copy.appointmentServicesAdded);
      setIsCustomerPanelOpen(false);
    } catch (caught: unknown) {
      if (appointments.isDetailsRequestCurrent(requestSequence)) {
        appointments.setSelectedAppointmentId(previousAppointmentId);
        setContextNotice(errorMessage(caught, copy.appointmentDetailsFailed));
      }
    } finally {
      if (appointments.isDetailsRequestCurrent(requestSequence)) {
        appointments.setIsLoadingAppointmentDetails(false);
      }
    }
  }

  function applyCustomerIdentity(
    customerId: number | null,
    code: string,
    name: string,
    mobile: string | null,
  ) {
    setSelectedCustomer(customerId
      ? { id: customerId, code, fullName: name, mobile: mobile ?? '' }
      : null);
    setGuestName(name || copy.walkInCustomer);
    setGuestMobile(mobile ?? '');
    setCustomerSearch('');
    setCustomerResults([]);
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
    applyCustomerIdentity(customer.id, customer.code, customer.fullName, customer.mobile);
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

  async function calculateQuote(silent = false) {
    const requestSequence = ++quoteRequestSequenceRef.current;
    if (!silent) setValidationAttempted(true);
    const errors = adjustmentErrors();
    if (!workspace || draft.lines.length === 0 || errors.length > 0) {
      setIsQuoting(false);
      if (!silent && errors.length > 0) setError(errors[0]);
      return;
    }

    setIsQuoting(true);
    if (!silent) setError(null);
    try {
      const result = await requestCheckoutQuote(session.accessToken, buildSaleRequest());
      if (requestSequence !== quoteRequestSequenceRef.current) return;
      setQuote(result);
      payments.initializePayments(result, workspace.paymentMethods);
      saleIdempotencyKeyRef.current = createKey('pos');
      setError(null);
    } catch (caught: unknown) {
      if (requestSequence !== quoteRequestSequenceRef.current) return;
      setQuote(null);
      payments.resetPayments();
      setError(errorMessage(caught, t('quoteFailed')));
    } finally {
      if (requestSequence === quoteRequestSequenceRef.current) setIsQuoting(false);
    }
  }

  function paymentMethod(id: number) {
    return payments.paymentMethod(workspace?.paymentMethods ?? [], id);
  }

  function paymentError(payment: PaymentDraft) {
    return payments.paymentError(workspace?.paymentMethods ?? [], payment, copy);
  }

  const allPaymentsValid = Boolean(
    quote && (
      billTotal === 0
        ? payments.payments.length === 0
        : payments.payments.length > 0 &&
          payments.payments.length <= 10 &&
          payments.payments.every((payment) => !paymentError(payment)) &&
          roundCurrency(paymentTotal, digits) === roundCurrency(billTotal, digits)
    ),
  );

  function requestPaymentReview() {
    setValidationAttempted(true);
    if (!allPaymentsValid) {
      setError(
        paymentDifference !== 0
          ? copy.paymentTotalMismatch
          : payments.payments.map(paymentError).find(Boolean) ?? copy.paymentTotalMismatch,
      );
      return;
    }
    setError(null);
    setIsPaymentReviewOpen(true);
  }

  async function completeSale() {
    if (
      !workspace ||
      !quote ||
      !allPaymentsValid ||
      !workspace.branch.canCreateSale ||
      isCompleting
    ) return;

    const idempotencyKey = saleIdempotencyKeyRef.current ?? createKey('pos');
    saleIdempotencyKeyRef.current = idempotencyKey;
    const operationOwner = sessionIdentity;
    setIsCompleting(true);
    setError(null);

    try {
      const paymentRows = payments.payments.map((payment) => {
        const method = paymentMethod(payment.salonPaymentMethodId)!;
        return {
          salonPaymentMethodId: payment.salonPaymentMethodId,
          amount: Number(payment.amountText),
          cashTenderedAmount: method.isCash ? Number(payment.cashTenderedText) : null,
          externalReference: method.isCash ? null : payment.externalReference.trim(),
          maskedDisplayData: null as null,
        };
      });
      const result = await postCheckoutSale(
        session.accessToken,
        buildSaleRequest(),
        paymentRows,
        idempotencyKey,
      );
      if (sessionIdentityRef.current !== operationOwner) return;

      setCompletedInvoice(result);
      setIsPaymentReviewOpen(false);
      setIsPaymentOpen(false);
      saleIdempotencyKeyRef.current = null;
    } catch (caught: unknown) {
      setError(errorMessage(caught, t('saleFailed')));
    } finally {
      setIsCompleting(false);
    }
  }

  function resetSale() {
    reset();
    resetContextState();
    setQuote(null);
    payments.resetPayments();
    setCompletedInvoice(null);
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

  function openTools(tab: 'held' | 'barcode') {
    window.dispatchEvent(new CustomEvent(OPEN_POS_TOOLS_EVENT, { detail: tab }));
  }

  function openInvoices() {
    document.querySelector<HTMLButtonElement>('.invoice-history-launcher, .phase-four-launcher')?.click();
  }

  function addPayment() {
    payments.addPayment(workspace?.paymentMethods ?? [], paymentDifference, digits);
  }

  function updatePayment(key: string, patch: Partial<PaymentDraft>) {
    payments.updatePayment(workspace?.paymentMethods ?? [], key, patch);
  }

  function updatePaymentAmount(key: string, amountText: string) {
    payments.updatePaymentAmount(workspace?.paymentMethods ?? [], key, amountText);
  }

  function useRemainingPayment(key: string) {
    const otherTotal = payments.payments
      .filter((payment) => payment.key !== key)
      .reduce((total, payment) => total + safeNumber(payment.amountText), 0);
    const remaining = Math.max(
      roundCurrency(billTotal - otherTotal, digits),
      0,
    ).toFixed(digits);
    payments.updatePaymentAmount(workspace?.paymentMethods ?? [], key, remaining);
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
      customerSearch,
      customerSearchError,
      customerResults,
      handleCreatedCustomer,
      hasCustomerIdentity,
      isNewCustomerOpen,
      isOpen: isCustomerPanelOpen,
      isSearchingCustomers,
      openAppointmentPicker,
      selectedCustomer,
      setCustomerSearch,
      setIsNewCustomerOpen,
      setPendingCustomerRequiredItem,
      clearSelection: clearCustomerSelection,
      select: selectCustomer,
      toggle: toggleCustomerPanel,
    },
    draft,
    employees,
    error,
    isCompleting,
    isLoading,
    isLoadingEmployees,
    isOnline,
    isQuoting,
    isSwitchingBranch,
    mobileView,
    payment: {
      add: addPayment,
      billTotal,
      close: () => setIsPaymentOpen(false),
      confirm: completeSale,
      difference: paymentDifference,
      error: paymentError,
      isOpen: isPaymentOpen,
      isReviewOpen: isPaymentReviewOpen,
      method: paymentMethod,
      open: () => setIsPaymentOpen(true),
      requestReview: requestPaymentReview,
      reviewBack: () => setIsPaymentReviewOpen(false),
      setSplitOpen: payments.setIsSplitPaymentOpen,
      splitOpen: payments.isSplitPaymentOpen,
      total: paymentTotal,
      update: updatePayment,
      updateAmount: updatePaymentAmount,
      useRemaining: useRemainingPayment,
      payments: payments.payments,
      remove: payments.removePayment,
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
      openInvoices,
      openTools,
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
      selectAppointment,
    },
    selectedAppointment,
  };
}

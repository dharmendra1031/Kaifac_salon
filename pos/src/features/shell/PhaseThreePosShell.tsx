import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { ApiError, apiRequest } from '../../core/apiClient';
import { usePosLocale } from '../../core/locale';
import type {
  PosAppointmentDetails,
  PosAppointmentPage,
  PosAppointmentSummary,
  PosCatalogItem,
  PosCustomerList,
  PosCustomerSummary,
  PosDiscountMethod,
  PosEmployeeSummary,
  PosInvoice,
  PosItemType,
  PosPaymentMethod,
  PosSaleQuote,
  PosSession,
  PosWorkspace as PosWorkspaceResult,
} from '../../core/types';
import { PosSaleProvider, usePosSale } from '../sale/PosSaleProvider';

type PhaseThreeSaleRequest = {
  branchId: string;
  customerId: string | null;
  guestName: string | null;
  guestMobile: string | null;
  appointmentId: string | null;
  localBusinessDate: string | null;
  notes: string | null;
  lines: Array<{
    type: PosItemType;
    itemId: string;
    quantity: number;
    chargedUnitPrice: number | null;
    priceOverrideReason: string | null;
    notes: null;
    employees: Array<{ employeeId: string; isPrimary: boolean; contributionPercentage: number | null }>;
  }>;
  discounts: Array<{
    lineIndex: number | null;
    calculationMethod: PosDiscountMethod;
    value: number;
    reason: string;
  }>;
};

type SelectedCustomer = Pick<PosCustomerSummary, 'id' | 'code' | 'fullName' | 'mobile'>;
type LineDiscountDraft = { calculationMethod: PosDiscountMethod; valueText: string; reason: string };
type LineOverrideDraft = { priceText: string; reason: string };
type PaymentDraft = {
  key: string;
  salonPaymentMethodId: string;
  amountText: string;
  cashTenderedText: string;
  externalReference: string;
};

type PhaseThreeCopy = { [K in keyof typeof phaseThreeCopy.en]: string };

const emptyLineDiscount: LineDiscountDraft = {
  calculationMethod: 'AMOUNT',
  valueText: '',
  reason: '',
};

const emptyLineOverride: LineOverrideDraft = {
  priceText: '',
  reason: '',
};

const phaseThreeCopy = {
  en: {
    customerSearch: 'Customer search',
    customerSearchPlaceholder: 'Search by name, mobile or customer code',
    customerSearchHint: 'Enter at least 2 characters.',
    noCustomers: 'No matching customers found.',
    selectedCustomer: 'Selected customer',
    useWalkIn: 'Use walk-in guest',
    todayAppointments: "Today's appointment",
    noAppointment: 'No appointment',
    appointmentHelp: 'Only checked-in or in-service appointments can be billed.',
    appointmentServicesAdded: 'Appointment services and employees were added.',
    customerSearchFailed: 'Unable to search customers.',
    appointmentLoadFailed: 'Appointments are unavailable for this account.',
    employeeLoadFailed: 'Employees are unavailable for this account.',
    appointmentDetailsFailed: 'Unable to load appointment details.',
    employee: 'Employee',
    unassigned: 'Unassigned',
    lineOptions: 'Line options',
    lineDiscount: 'Line discount',
    invoiceDiscount: 'Invoice discount',
    priceOverride: 'Price override',
    catalogPrice: 'Catalog price',
    chargedPrice: 'Charged price',
    clearLineOptions: 'Clear line options',
    reasonRequired: 'Reason is required.',
    invalidDiscount: 'Enter a valid discount.',
    invalidPrice: 'Enter a valid non-negative price.',
    adjustmentPermission: 'This account cannot apply discounts or price overrides.',
    splitPayment: 'Split payment',
    paymentAmount: 'Payment amount',
    addPayment: 'Add payment',
    removePayment: 'Remove payment',
    useRemaining: 'Use remaining',
    remaining: 'Remaining',
    overpaid: 'Overpaid',
    paymentTotal: 'Payment total',
    paymentMethod: 'Payment method',
    maxPayments: 'Maximum 10 payment rows are allowed.',
    paymentAmountRequired: 'Enter a positive payment amount.',
    cashTenderRequired: 'Cash tender must cover this cash payment.',
    paymentReferenceRequired: 'Reference is required for non-cash payment.',
    paymentTotalMismatch: 'Payment total must exactly match the bill total.',
    reviewAndPay: 'Review and pay',
    paymentRows: 'Payment rows',
    noPaymentMethods: 'No payment methods are available.',
  },
  ar: {
    customerSearch: 'بحث العميل',
    customerSearchPlaceholder: 'ابحث بالاسم أو الهاتف أو رمز العميل',
    customerSearchHint: 'أدخل حرفين على الأقل.',
    noCustomers: 'لا يوجد عملاء مطابقون.',
    selectedCustomer: 'العميل المحدد',
    useWalkIn: 'استخدام عميل عابر',
    todayAppointments: 'موعد اليوم',
    noAppointment: 'بدون موعد',
    appointmentHelp: 'يمكن فوترة المواعيد التي تم تسجيل وصولها أو بدأت خدمتها فقط.',
    appointmentServicesAdded: 'تمت إضافة خدمات الموعد والموظفين.',
    customerSearchFailed: 'تعذر البحث عن العملاء.',
    appointmentLoadFailed: 'المواعيد غير متاحة لهذا الحساب.',
    employeeLoadFailed: 'الموظفون غير متاحين لهذا الحساب.',
    appointmentDetailsFailed: 'تعذر تحميل تفاصيل الموعد.',
    employee: 'الموظف',
    unassigned: 'غير محدد',
    lineOptions: 'خيارات السطر',
    lineDiscount: 'خصم السطر',
    invoiceDiscount: 'خصم الفاتورة',
    priceOverride: 'تعديل السعر',
    catalogPrice: 'سعر الكتالوج',
    chargedPrice: 'السعر المحصل',
    clearLineOptions: 'مسح خيارات السطر',
    reasonRequired: 'السبب مطلوب.',
    invalidDiscount: 'أدخل خصماً صالحاً.',
    invalidPrice: 'أدخل سعراً صالحاً غير سالب.',
    adjustmentPermission: 'لا يمكن لهذا الحساب تطبيق خصم أو تعديل السعر.',
    splitPayment: 'تقسيم الدفع',
    paymentAmount: 'مبلغ الدفع',
    addPayment: 'إضافة دفعة',
    removePayment: 'حذف الدفعة',
    useRemaining: 'استخدام المتبقي',
    remaining: 'المتبقي',
    overpaid: 'الزيادة',
    paymentTotal: 'إجمالي الدفع',
    paymentMethod: 'طريقة الدفع',
    maxPayments: 'الحد الأقصى 10 دفعات.',
    paymentAmountRequired: 'أدخل مبلغ دفع موجباً.',
    cashTenderRequired: 'يجب أن يغطي النقد المستلم مبلغ الدفعة النقدية.',
    paymentReferenceRequired: 'المرجع مطلوب للدفع غير النقدي.',
    paymentTotalMismatch: 'يجب أن يساوي إجمالي الدفع إجمالي الفاتورة تماماً.',
    reviewAndPay: 'مراجعة والدفع',
    paymentRows: 'دفعات السداد',
    noPaymentMethods: 'لا توجد طرق دفع متاحة.',
  },
} as const;

export function PhaseThreePosShell({
  languageControl,
  session,
  onLogout,
  onSwitchBranch,
}: {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
  onSwitchBranch: (branchId: string) => Promise<void>;
}) {
  return (
    <PosSaleProvider branchId={session.user.currentBranchId || session.user.defaultBranchId}>
      <PhaseThreeWorkspace
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onSwitchBranch={onSwitchBranch}
      />
    </PosSaleProvider>
  );
}

function PhaseThreeWorkspace({
  languageControl,
  session,
  onLogout,
  onSwitchBranch,
}: {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
  onSwitchBranch: (branchId: string) => Promise<void>;
}) {
  const { locale, t } = usePosLocale();
  const copy: PhaseThreeCopy = phaseThreeCopy[locale];
  const searchInputRef = useRef<HTMLInputElement>(null);
  const appointmentRequestSequenceRef = useRef(0);
  const saleIdempotencyKeyRef = useRef<string | null>(null);
  const {
    draft,
    addItem,
    changeQuantity,
    removeItem,
    reconcileCatalog,
    setGuestName,
    setGuestMobile,
    setNotes,
    setDiscount,
    reset,
  } = usePosSale();

  const [workspace, setWorkspace] = useState<PosWorkspaceResult | null>(null);
  const [catalog, setCatalog] = useState<PosCatalogItem[]>([]);
  const [search, setSearch] = useState('');
  const [typeFilter, setTypeFilter] = useState<'ALL' | PosItemType>('ALL');
  const [quote, setQuote] = useState<PosSaleQuote | null>(null);
  const [payments, setPayments] = useState<PaymentDraft[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [isQuoting, setIsQuoting] = useState(false);
  const [isCompleting, setIsCompleting] = useState(false);
  const [isSwitchingBranch, setIsSwitchingBranch] = useState(false);
  const [validationAttempted, setValidationAttempted] = useState(false);
  const [isPaymentReviewOpen, setIsPaymentReviewOpen] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [completedInvoice, setCompletedInvoice] = useState<PosInvoice | null>(null);

  const [customerSearch, setCustomerSearch] = useState('');
  const [customerResults, setCustomerResults] = useState<PosCustomerSummary[]>([]);
  const [selectedCustomer, setSelectedCustomer] = useState<SelectedCustomer | null>(null);
  const [appointments, setAppointments] = useState<PosAppointmentSummary[]>([]);
  const [selectedAppointmentId, setSelectedAppointmentId] = useState('');
  const [employees, setEmployees] = useState<PosEmployeeSummary[]>([]);
  const [lineEmployeeIds, setLineEmployeeIds] = useState<Record<string, string>>({});
  const [lineDiscounts, setLineDiscounts] = useState<Record<string, LineDiscountDraft>>({});
  const [lineOverrides, setLineOverrides] = useState<Record<string, LineOverrideDraft>>({});
  const [isSearchingCustomers, setIsSearchingCustomers] = useState(false);
  const [isLoadingAppointments, setIsLoadingAppointments] = useState(false);
  const [isLoadingEmployees, setIsLoadingEmployees] = useState(false);
  const [isLoadingAppointmentDetails, setIsLoadingAppointmentDetails] = useState(false);
  const [customerSearchError, setCustomerSearchError] = useState<string | null>(null);
  const [contextNotice, setContextNotice] = useState<string | null>(null);

  const currency = quote?.totals.currencyCode ?? workspace?.branch.currencyCode ?? '';
  const digits = quote?.totals.currencyDecimalDigits ?? workspace?.branch.currencyDecimalDigits ?? 2;
  const canAdjust = Boolean(workspace?.branch.canApplyDiscount);

  const selectableAppointments = useMemo(
    () => appointments.filter((appointment) => {
      const status = appointment.status.toUpperCase();
      return status === 'CHECKED_IN' || status === 'IN_SERVICE';
    }),
    [appointments],
  );

  const filteredCatalog = useMemo(() => {
    const normalized = search.trim().toLocaleLowerCase(locale);
    return catalog.filter((item) => {
      if (typeFilter !== 'ALL' && item.type !== typeFilter) return false;
      if (!normalized) return true;
      return [item.code, item.nameEnglish, item.nameArabic]
        .some((value) => value.toLocaleLowerCase(locale).includes(normalized));
    });
  }, [catalog, locale, search, typeFilter]);

  const hasCustomerIdentity = Boolean(selectedCustomer?.id || draft.guestName.trim());
  const hasLineAdjustments = Object.values(lineDiscounts).some((item) => item.valueText.trim()) ||
    Object.values(lineOverrides).some((item) => item.priceText.trim());
  const hasDraftData = Boolean(
    draft.lines.length ||
    draft.guestName.trim() ||
    draft.guestMobile.trim() ||
    draft.notes.trim() ||
    draft.discount.valueText.trim() ||
    selectedCustomer ||
    selectedAppointmentId ||
    Object.values(lineEmployeeIds).some(Boolean) ||
    hasLineAdjustments,
  );

  const paymentTotal = roundCurrency(
    payments.reduce((total, payment) => total + safeNumber(payment.amountText), 0),
    digits,
  );
  const billTotal = quote?.totals.grandTotalAmount ?? 0;
  const paymentDifference = roundCurrency(billTotal - paymentTotal, digits);

  useEffect(() => {
    const controller = new AbortController();
    void loadWorkspace(controller.signal);
    return () => controller.abort();
  }, [draft.branchId, session.accessToken]);

  useEffect(() => {
    resetContextState();
  }, [draft.branchId]);

  useEffect(() => {
    invalidateQuote();
  }, [draft, selectedCustomer?.id, selectedAppointmentId, lineEmployeeIds, lineDiscounts, lineOverrides]);

  useEffect(() => {
    setIsPaymentReviewOpen(false);
  }, [payments]);

  useEffect(() => {
    const ids = new Set(draft.lines.map((line) => line.id));
    setLineEmployeeIds((current) => pruneRecord(current, ids));
    setLineDiscounts((current) => pruneRecord(current, ids));
    setLineOverrides((current) => pruneRecord(current, ids));
  }, [draft.lines]);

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

  function invalidateQuote() {
    setQuote(null);
    setPayments([]);
    setCompletedInvoice(null);
    setIsPaymentReviewOpen(false);
    saleIdempotencyKeyRef.current = null;
  }

  function resetContextState() {
    appointmentRequestSequenceRef.current += 1;
    setSelectedCustomer(null);
    setCustomerSearch('');
    setCustomerResults([]);
    setSelectedAppointmentId('');
    setAppointments([]);
    setEmployees([]);
    setLineEmployeeIds({});
    setLineDiscounts({});
    setLineOverrides({});
    setCustomerSearchError(null);
    setContextNotice(null);
  }

  async function loadWorkspace(signal?: AbortSignal) {
    setIsLoading(true);
    setError(null);
    try {
      const branchId = encodeURIComponent(draft.branchId);
      const [workspaceResult, catalogResult] = await Promise.all([
        apiRequest<PosWorkspaceResult>(
          `/api/pos/workspace?branchId=${branchId}`,
          { signal },
          session.accessToken,
        ),
        apiRequest<PosCatalogItem[]>(
          `/api/pos/catalog?branchId=${branchId}&limit=200`,
          { signal },
          session.accessToken,
        ),
      ]);
      setWorkspace(workspaceResult);
      setCatalog(catalogResult);
      reconcileCatalog(catalogResult);
      void loadContextOptions(workspaceResult, signal);
    } catch (caught: unknown) {
      if (signal?.aborted) return;
      setWorkspace(null);
      setCatalog([]);
      setError(errorMessage(caught, t('catalogLoadFailed')));
    } finally {
      if (!signal?.aborted) setIsLoading(false);
    }
  }

  async function loadContextOptions(result: PosWorkspaceResult, signal?: AbortSignal) {
    setIsLoadingAppointments(true);
    setIsLoadingEmployees(true);
    setContextNotice(null);
    const branchId = encodeURIComponent(result.branch.id);
    const date = encodeURIComponent(result.branch.todayLocalDate);
    const [appointmentResult, employeeResult] = await Promise.allSettled([
      apiRequest<PosAppointmentPage>(
        `/api/appointments/?branchId=${branchId}&from=${date}&to=${date}&page=1&pageSize=100`,
        { signal },
        session.accessToken,
      ),
      apiRequest<PosEmployeeSummary[]>(
        `/api/employees/?branchId=${branchId}&includeInactive=false`,
        { signal },
        session.accessToken,
      ),
    ]);
    if (signal?.aborted) return;
    const notices: string[] = [];
    if (appointmentResult.status === 'fulfilled') {
      setAppointments([...appointmentResult.value.items].sort((a, b) =>
        a.localStartTime.localeCompare(b.localStartTime)));
    } else {
      setAppointments([]);
      notices.push(copy.appointmentLoadFailed);
    }
    if (employeeResult.status === 'fulfilled') {
      setEmployees(employeeResult.value.filter((employee) => employee.isActive));
    } else {
      setEmployees([]);
      notices.push(copy.employeeLoadFailed);
    }
    setContextNotice(notices.join(' ') || null);
    setIsLoadingAppointments(false);
    setIsLoadingEmployees(false);
  }

  async function searchCustomers(query: string, signal: AbortSignal) {
    setIsSearchingCustomers(true);
    setCustomerSearchError(null);
    try {
      const result = await apiRequest<PosCustomerList>(
        `/api/customers/?page=1&pageSize=10&search=${encodeURIComponent(query)}`,
        { signal },
        session.accessToken,
      );
      if (!signal.aborted) setCustomerResults(result.items.filter((customer) => customer.isActive));
    } catch (caught: unknown) {
      if (signal.aborted || isAbortError(caught)) return;
      setCustomerResults([]);
      setCustomerSearchError(errorMessage(caught, copy.customerSearchFailed));
    } finally {
      if (!signal.aborted) setIsSearchingCustomers(false);
    }
  }

  async function handleBranchChange(branchId: string) {
    if (!branchId || branchId === session.user.currentBranchId || isSwitchingBranch) return;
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

  function selectCustomer(customer: PosCustomerSummary) {
    appointmentRequestSequenceRef.current += 1;
    setIsLoadingAppointmentDetails(false);
    setSelectedCustomer({
      id: customer.id,
      code: customer.code,
      fullName: customer.fullName,
      mobile: customer.mobile,
    });
    setSelectedAppointmentId('');
    setCustomerSearch('');
    setCustomerResults([]);
    setGuestName(customer.fullName);
    setGuestMobile(customer.mobile);
  }

  function clearCustomerSelection() {
    appointmentRequestSequenceRef.current += 1;
    setIsLoadingAppointmentDetails(false);
    setSelectedCustomer(null);
    setSelectedAppointmentId('');
    setCustomerSearch('');
    setCustomerResults([]);
    setGuestName('');
    setGuestMobile('');
  }

  async function selectAppointment(appointmentId: string) {
    const requestSequence = ++appointmentRequestSequenceRef.current;
    setSelectedAppointmentId(appointmentId);
    setContextNotice(null);
    if (!appointmentId) return;
    const summary = appointments.find((item) => item.id === appointmentId);
    if (summary) {
      applyCustomerIdentity(summary.customerId, '', summary.customerDisplayName, summary.customerMobile);
    }
    setIsLoadingAppointmentDetails(true);
    try {
      const details = await apiRequest<PosAppointmentDetails>(
        `/api/appointments/${encodeURIComponent(appointmentId)}`,
        {},
        session.accessToken,
      );
      if (requestSequence !== appointmentRequestSequenceRef.current) return;
      applyCustomerIdentity(
        details.customerId,
        details.customerCode ?? '',
        details.customerDisplayName,
        details.customerMobile,
      );
      const appointmentServiceIds = new Set(details.services.map((service) => service.serviceId));
      draft.lines.forEach((line) => {
        if (line.type === 'SERVICE' && !appointmentServiceIds.has(line.id)) removeCartLine(line.id);
      });
      details.services.forEach((service) => {
        const item = catalog.find((candidate) =>
          candidate.type === 'SERVICE' && candidate.id === service.serviceId);
        if (!item) return;
        if (!draft.lines.some((line) => line.id === item.id)) addItem(item);
        changeQuantity(item.id, service.quantity);
      });
      setLineEmployeeIds((current) => {
        const next = { ...current };
        details.services.forEach((service) => {
          const primary = service.employees.find((employee) => employee.isPrimary) ?? service.employees[0];
          if (primary) next[service.serviceId] = primary.employeeId;
        });
        return next;
      });
      setContextNotice(copy.appointmentServicesAdded);
    } catch (caught: unknown) {
      if (requestSequence === appointmentRequestSequenceRef.current) {
        setSelectedAppointmentId('');
        setContextNotice(errorMessage(caught, copy.appointmentDetailsFailed));
      }
    } finally {
      if (requestSequence === appointmentRequestSequenceRef.current) {
        setIsLoadingAppointmentDetails(false);
      }
    }
  }

  function applyCustomerIdentity(
    customerId: string | null,
    code: string,
    name: string,
    mobile: string | null,
  ) {
    setSelectedCustomer(customerId ? { id: customerId, code, fullName: name, mobile: mobile ?? '' } : null);
    setGuestName(name);
    setGuestMobile(mobile ?? '');
    setCustomerSearch('');
    setCustomerResults([]);
  }

  function setLineEmployee(lineId: string, employeeId: string) {
    setLineEmployeeIds((current) => updateRecord(current, lineId, employeeId));
  }

  function setLineDiscount(lineId: string, value: LineDiscountDraft) {
    setLineDiscounts((current) => ({ ...current, [lineId]: value }));
  }

  function setLineOverride(lineId: string, value: LineOverrideDraft) {
    setLineOverrides((current) => ({ ...current, [lineId]: value }));
  }

  function clearLineOptions(lineId: string) {
    setLineDiscounts((current) => omitKey(current, lineId));
    setLineOverrides((current) => omitKey(current, lineId));
  }

  function removeCartLine(lineId: string) {
    removeItem(lineId);
    setLineEmployeeIds((current) => omitKey(current, lineId));
    clearLineOptions(lineId);
  }

  function buildSaleRequest(): PhaseThreeSaleRequest {
    const discounts: PhaseThreeSaleRequest['discounts'] = [];
    const invoiceDiscountValue = Number(draft.discount.valueText);
    if (draft.discount.valueText.trim() && Number.isFinite(invoiceDiscountValue) && invoiceDiscountValue > 0) {
      discounts.push({
        lineIndex: null,
        calculationMethod: draft.discount.calculationMethod,
        value: invoiceDiscountValue,
        reason: draft.discount.reason.trim(),
      });
    }
    draft.lines.forEach((line, lineIndex) => {
      const lineDiscount = lineDiscounts[line.id];
      const value = Number(lineDiscount?.valueText);
      if (lineDiscount?.valueText.trim() && Number.isFinite(value) && value > 0) {
        discounts.push({
          lineIndex,
          calculationMethod: lineDiscount.calculationMethod,
          value,
          reason: lineDiscount.reason.trim(),
        });
      }
    });
    const customerId = selectedCustomer?.id ?? null;
    return {
      branchId: draft.branchId,
      customerId,
      guestName: customerId ? null : draft.guestName.trim() || null,
      guestMobile: customerId ? null : draft.guestMobile.trim() || null,
      appointmentId: selectedAppointmentId || null,
      localBusinessDate: workspace?.branch.todayLocalDate ?? null,
      notes: draft.notes.trim() || null,
      lines: draft.lines.map((line) => {
        const override = lineOverrides[line.id];
        const overrideValue = Number(override?.priceText);
        const hasOverride = Boolean(override?.priceText.trim()) &&
          Number.isFinite(overrideValue) &&
          overrideValue !== line.unitPrice;
        const employeeId = line.type === 'SERVICE' ? lineEmployeeIds[line.id] : null;
        return {
          type: line.type,
          itemId: line.id,
          quantity: line.quantity,
          chargedUnitPrice: hasOverride ? overrideValue : null,
          priceOverrideReason: hasOverride ? override.reason.trim() || null : null,
          notes: null,
          employees: employeeId
            ? [{ employeeId, isPrimary: true, contributionPercentage: null }]
            : [],
        };
      }),
      discounts,
    };
  }

  function adjustmentErrors(): string[] {
    const errors: string[] = [];
    if (!hasCustomerIdentity) errors.push(t('guestNameRequired'));
    if (draft.discount.valueText.trim()) {
      const value = Number(draft.discount.valueText);
      if (!Number.isFinite(value) || value <= 0 ||
        (draft.discount.calculationMethod === 'PERCENTAGE' && value > 100)) {
        errors.push(copy.invalidDiscount);
      }
      if (!draft.discount.reason.trim()) errors.push(copy.reasonRequired);
    }
    draft.lines.forEach((line) => {
      const discount = lineDiscounts[line.id];
      if (discount?.valueText.trim()) {
        const value = Number(discount.valueText);
        if (!Number.isFinite(value) || value <= 0 ||
          (discount.calculationMethod === 'PERCENTAGE' && value > 100)) {
          errors.push(copy.invalidDiscount);
        }
        if (!discount.reason.trim()) errors.push(copy.reasonRequired);
      }
      const override = lineOverrides[line.id];
      if (override?.priceText.trim()) {
        const value = Number(override.priceText);
        if (!Number.isFinite(value) || value < 0) errors.push(copy.invalidPrice);
        if (value !== line.unitPrice && !override.reason.trim()) errors.push(copy.reasonRequired);
      }
    });
    return [...new Set(errors)];
  }

  async function calculateQuote() {
    setValidationAttempted(true);
    const errors = adjustmentErrors();
    if (!workspace || draft.lines.length === 0 || errors.length > 0) {
      if (errors.length > 0) setError(errors[0]);
      return;
    }
    setIsQuoting(true);
    setError(null);
    try {
      const result = await apiRequest<PosSaleQuote>(
        '/api/pos/quote',
        { method: 'POST', body: JSON.stringify({ sale: buildSaleRequest() }) },
        session.accessToken,
      );
      setQuote(result);
      setPayments(createInitialPayments(result, workspace.paymentMethods));
      saleIdempotencyKeyRef.current = createKey('pos');
    } catch (caught: unknown) {
      setQuote(null);
      setPayments([]);
      setError(errorMessage(caught, t('quoteFailed')));
    } finally {
      setIsQuoting(false);
    }
  }

  function updatePayment(key: string, patch: Partial<PaymentDraft>) {
    setPayments((current) => current.map((payment) => {
      if (payment.key !== key) return payment;
      const next = { ...payment, ...patch };
      if (patch.salonPaymentMethodId !== undefined) {
        const method = workspace?.paymentMethods.find((item) =>
          item.salonPaymentMethodId === patch.salonPaymentMethodId);
        next.externalReference = '';
        next.cashTenderedText = method?.isCash ? next.amountText : '';
      }
      return next;
    }));
  }

  function updatePaymentAmount(key: string, amountText: string) {
    setPayments((current) => current.map((payment) => {
      if (payment.key !== key) return payment;
      const method = paymentMethod(payment.salonPaymentMethodId);
      const shouldFollowAmount = method?.isCash &&
        (!payment.cashTenderedText.trim() ||
          safeNumber(payment.cashTenderedText) === safeNumber(payment.amountText));
      return {
        ...payment,
        amountText,
        cashTenderedText: shouldFollowAmount ? amountText : payment.cashTenderedText,
      };
    }));
  }

  function addPayment() {
    if (!quote || payments.length >= 10 || !workspace?.paymentMethods.length) return;
    const key = createKey('payment');
    const amount = Math.max(paymentDifference, 0);
    const method = workspace.paymentMethods[0];
    setPayments((current) => [...current, {
      key,
      salonPaymentMethodId: method.salonPaymentMethodId,
      amountText: amount > 0 ? amount.toFixed(digits) : '',
      cashTenderedText: method.isCash && amount > 0 ? amount.toFixed(digits) : '',
      externalReference: '',
    }]);
  }

  function removePayment(key: string) {
    setPayments((current) => current.filter((payment) => payment.key !== key));
  }

  function useRemaining(key: string) {
    if (!quote) return;
    const otherTotal = payments
      .filter((payment) => payment.key !== key)
      .reduce((total, payment) => total + safeNumber(payment.amountText), 0);
    updatePaymentAmount(key, Math.max(roundCurrency(billTotal - otherTotal, digits), 0).toFixed(digits));
  }

  function paymentMethod(id: string): PosPaymentMethod | null {
    return workspace?.paymentMethods.find((method) => method.salonPaymentMethodId === id) ?? null;
  }

  function paymentError(payment: PaymentDraft): string | null {
    const amount = Number(payment.amountText);
    const method = paymentMethod(payment.salonPaymentMethodId);
    if (!method || !Number.isFinite(amount) || amount <= 0) return copy.paymentAmountRequired;
    if (method.isCash) {
      const tender = Number(payment.cashTenderedText);
      if (!Number.isFinite(tender) || tender < amount) return copy.cashTenderRequired;
    } else if (!payment.externalReference.trim()) {
      return copy.paymentReferenceRequired;
    }
    return null;
  }

  const allPaymentsValid = Boolean(
    quote &&
    (billTotal === 0
      ? payments.length === 0
      : payments.length > 0 &&
        payments.length <= 10 &&
        payments.every((payment) => !paymentError(payment)) &&
        roundCurrency(paymentTotal, digits) === roundCurrency(billTotal, digits)),
  );

  function requestPaymentReview() {
    setValidationAttempted(true);
    if (!allPaymentsValid) {
      setError(paymentDifference !== 0
        ? copy.paymentTotalMismatch
        : payments.map(paymentError).find(Boolean) ?? copy.paymentTotalMismatch);
      return;
    }
    setError(null);
    setIsPaymentReviewOpen(true);
  }

  async function completeSale() {
    if (!workspace || !quote || !allPaymentsValid || !workspace.branch.canCreateSale || isCompleting) return;
    const idempotencyKey = saleIdempotencyKeyRef.current ?? createKey('pos');
    saleIdempotencyKeyRef.current = idempotencyKey;
    setIsCompleting(true);
    setError(null);
    try {
      const result = await apiRequest<PosInvoice>(
        '/api/pos/sales',
        {
          method: 'POST',
          body: JSON.stringify({
            sale: buildSaleRequest(),
            payments: payments.map((payment) => {
              const method = paymentMethod(payment.salonPaymentMethodId)!;
              return {
                salonPaymentMethodId: payment.salonPaymentMethodId,
                amount: Number(payment.amountText),
                cashTenderedAmount: method.isCash ? Number(payment.cashTenderedText) : null,
                externalReference: method.isCash ? null : payment.externalReference.trim(),
                maskedDisplayData: null,
              };
            }),
            idempotencyKey,
          }),
        },
        session.accessToken,
      );
      setCompletedInvoice(result);
      setIsPaymentReviewOpen(false);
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
    setPayments([]);
    setCompletedInvoice(null);
    setValidationAttempted(false);
    setIsPaymentReviewOpen(false);
    setError(null);
    setSearch('');
    setTypeFilter('ALL');
  }

  function handleReset() {
    if (!hasDraftData || window.confirm(t('clearDraftConfirm'))) resetSale();
  }

  function handleLogout() {
    if (hasDraftData && !window.confirm(t('logoutDraftConfirm'))) return;
    onLogout();
  }

  function changeLineQuantity(item: PosCatalogItem, next: number) {
    if (!Number.isFinite(next)) return;
    if (next <= 0) removeCartLine(item.id);
    else changeQuantity(item.id, next);
  }

  if (isLoading) return <LoadingWorkspace />;
  if (!workspace) return <WorkspaceUnavailable message={error ?? t('catalogLoadFailed')} onRetry={() => void loadWorkspace()} />;
  if (completedInvoice) {
    return <CompletedSale invoice={completedInvoice} currencyDigits={digits} onNewBilling={resetSale} />;
  }

  return (
    <div className="pos-app phase-three-pos">
      <header className="pos-header">
        <div>
          <h1>{t('newSale')}</h1>
          <span>{workspace.branch.name}</span>
        </div>
        <div className="user-box">
          <label>
            <span>{t('branch')}</span>
            <select
              disabled={isSwitchingBranch || session.user.branches.length <= 1}
              onChange={(event) => void handleBranchChange(event.target.value)}
              value={session.user.currentBranchId}
            >
              {session.user.branches.map((branch) => (
                <option key={branch.branchId} value={branch.branchId}>{branch.code} · {branch.name}</option>
              ))}
            </select>
          </label>
          {languageControl}
          <strong>{session.user.fullName}</strong>
          <span>{session.user.roles.join(' · ') || session.user.userType.replaceAll('_', ' ')}</span>
          <button className="button-secondary" onClick={handleLogout} type="button">{t('logout')}</button>
        </div>
      </header>

      {error && <div className="global-alert" role="alert">{error}</div>}

      <main className="pos-grid">
        <section className="workspace-panel catalog-panel">
          <div className="panel-heading">
            <div>
              <h2>{t('searchCatalog')}</h2>
              <small>{filteredCatalog.length} {locale === 'ar' ? 'عنصر' : 'items'}</small>
            </div>
            <button className="button-secondary" onClick={() => void loadWorkspace()} type="button">{t('refresh')}</button>
          </div>

          <div className="catalog-search">
            <input
              aria-label={t('searchCatalog')}
              onChange={(event) => setSearch(event.target.value)}
              placeholder={t('searchCatalog')}
              ref={searchInputRef}
              value={search}
            />
            {search && (
              <button className="catalog-search__clear" onClick={() => setSearch('')} type="button">×</button>
            )}
            <kbd>Ctrl K</kbd>
          </div>

          <div className="filter-row" role="group" aria-label={t('searchCatalog')}>
            {([
              ['ALL', t('all')],
              ['SERVICE', t('service')],
              ['PRODUCT', t('product')],
              ['MEMBERSHIP', t('membership')],
              ['PACKAGE', t('package')],
            ] as const).map(([value, label]) => (
              <button
                className={typeFilter === value ? 'filter-chip filter-chip--active' : 'filter-chip'}
                key={value}
                onClick={() => setTypeFilter(value)}
                type="button"
              >{label}</button>
            ))}
          </div>

          <div className="catalog-grid">
            {filteredCatalog.length === 0 ? (
              <div className="empty-state">
                <strong>{t('noItems')}</strong>
                <button className="button-secondary" onClick={() => { setSearch(''); setTypeFilter('ALL'); }} type="button">
                  {t('clearFilters')}
                </button>
              </div>
            ) : filteredCatalog.map((item) => {
              const unavailable = item.type === 'PRODUCT' && item.trackStock && item.availableQuantity <= 0;
              return (
                <article className={`catalog-card catalog-card--${item.type.toLowerCase()}`} key={`${item.type}-${item.id}`}>
                  <div>
                    <span className="catalog-card__type">{catalogTypeLabel(item.type, t)}</span>
                    <h3>{locale === 'ar' ? item.nameArabic : item.nameEnglish}</h3>
                    <p>{item.code}</p>
                  </div>
                  <strong>{formatMoney(item.unitPrice, workspace.branch.currencyCode, digits)}</strong>
                  {item.type === 'PRODUCT' && item.trackStock && (
                    <small>{unavailable ? t('outOfStock') : t('available', { quantity: item.availableQuantity })}</small>
                  )}
                  <button disabled={unavailable} onClick={() => addItem(item)} type="button">{t('add')}</button>
                </article>
              );
            })}
          </div>
        </section>

        <aside className="workspace-panel cart-panel phase-three-cart">
          <div className="panel-heading">
            <div><h2>{t('cart')}</h2><small>{draft.lines.length} {locale === 'ar' ? 'عنصر' : 'items'}</small></div>
            <button className="button-secondary" disabled={!hasDraftData} onClick={handleReset} type="button">{t('clear')}</button>
          </div>

          <section className="sale-context-panel">
            <label className="context-field customer-search-field">
              <span>{copy.customerSearch}</span>
              <input
                disabled={Boolean(selectedCustomer)}
                onChange={(event) => setCustomerSearch(event.target.value)}
                placeholder={copy.customerSearchPlaceholder}
                value={customerSearch}
              />
              {!selectedCustomer && customerSearch.trim().length < 2 && <small>{copy.customerSearchHint}</small>}
              {isSearchingCustomers && <small>{t('loadingWorkspace')}</small>}
              {customerSearchError && <small className="field-error">{customerSearchError}</small>}
              {!selectedCustomer && customerSearch.trim().length >= 2 && !isSearchingCustomers && customerResults.length === 0 && !customerSearchError && (
                <small>{copy.noCustomers}</small>
              )}
              {customerResults.length > 0 && (
                <div className="customer-results">
                  {customerResults.map((customer) => (
                    <button key={customer.id} onClick={() => selectCustomer(customer)} type="button">
                      <strong>{customer.fullName}</strong><small>{customer.code} · {customer.mobile}</small>
                    </button>
                  ))}
                </div>
              )}
            </label>

            {selectedCustomer && (
              <div className="selected-customer-card">
                <div><small>{copy.selectedCustomer}</small><strong>{selectedCustomer.fullName}</strong><span>{selectedCustomer.code} · {selectedCustomer.mobile}</span></div>
                <button className="button-secondary" onClick={clearCustomerSelection} type="button">{copy.useWalkIn}</button>
              </div>
            )}

            <label className="context-field">
              <span>{copy.todayAppointments}</span>
              <select
                disabled={isLoadingAppointments || isLoadingAppointmentDetails}
                onChange={(event) => void selectAppointment(event.target.value)}
                value={selectedAppointmentId}
              >
                <option value="">{copy.noAppointment}</option>
                {selectableAppointments.map((appointment) => (
                  <option key={appointment.id} value={appointment.id}>
                    {appointment.localStartTime.slice(0, 5)} · {appointment.customerDisplayName} · {appointment.appointmentNumber}
                  </option>
                ))}
              </select>
              <small>{copy.appointmentHelp}</small>
            </label>
            {contextNotice && <small className="context-notice">{contextNotice}</small>}
          </section>

          <div className="guest-form">
            <label className={validationAttempted && !hasCustomerIdentity ? 'field-invalid' : ''}>
              <span>{t('guestName')}</span>
              <input disabled={Boolean(selectedCustomer)} onChange={(event) => setGuestName(event.target.value)} value={draft.guestName} />
            </label>
            <label>
              <span>{t('guestMobile')} · {t('optional')}</span>
              <input disabled={Boolean(selectedCustomer)} inputMode="tel" onChange={(event) => setGuestMobile(event.target.value)} value={draft.guestMobile} />
            </label>
          </div>

          <div className="cart-lines phase-three-lines">
            {draft.lines.length === 0 ? (
              <div className="empty-state pos-empty-cart"><strong>{t('emptyCart')}</strong></div>
            ) : draft.lines.map((line, lineIndex) => {
              const lineDiscount = lineDiscounts[line.id] ?? emptyLineDiscount;
              const lineOverride = lineOverrides[line.id] ?? emptyLineOverride;
              const eligibleEmployees = line.type === 'SERVICE'
                ? employees.filter((employee) => {
                    const activeSkills = employee.skills?.filter((skill) => skill.isActive && skill.isBookable) ?? [];
                    return employee.isBookable && (activeSkills.length === 0 || activeSkills.some((skill) => skill.serviceId === line.id));
                  })
                : [];
              const quotedLine = quote?.lines[lineIndex];
              return (
                <article className="cart-line phase-three-line" key={`${line.type}-${line.id}`}>
                  <div className="line-main">
                    <div>
                      <strong>{locale === 'ar' ? line.nameArabic : line.nameEnglish}</strong>
                      <small>{formatMoney(line.unitPrice, workspace.branch.currencyCode, digits)} · <b>{formatMoney(line.unitPrice * line.quantity, workspace.branch.currencyCode, digits)}</b></small>
                      {quotedLine && <small>{copy.chargedPrice}: {formatMoney(quotedLine.unitPrice, currency, digits)} · {t('total')}: {formatMoney(quotedLine.totalAmount, currency, digits)}</small>}
                    </div>
                    <div className="quantity-stepper" aria-label={t('quantity')}>
                      <button onClick={() => changeLineQuantity(line, line.quantity - 1)} type="button">−</button>
                      <input min="1" onChange={(event) => changeLineQuantity(line, Number(event.target.value))} step="1" type="number" value={line.quantity} />
                      <button onClick={() => changeLineQuantity(line, line.quantity + 1)} type="button">+</button>
                    </div>
                    <button className="cart-line__remove" onClick={() => removeCartLine(line.id)} type="button">×</button>
                  </div>

                  {line.type === 'SERVICE' && (
                    <label className="line-employee-field">
                      <span>{copy.employee}</span>
                      <select disabled={isLoadingEmployees} onChange={(event) => setLineEmployee(line.id, event.target.value)} value={lineEmployeeIds[line.id] ?? ''}>
                        <option value="">{copy.unassigned}</option>
                        {eligibleEmployees.map((employee) => (
                          <option key={employee.id} value={employee.id}>{employee.code} · {locale === 'ar' ? employee.nameArabic : employee.nameEnglish}</option>
                        ))}
                      </select>
                    </label>
                  )}

                  <details className="line-adjustments">
                    <summary>{copy.lineOptions}</summary>
                    {!canAdjust ? (
                      <small>{copy.adjustmentPermission}</small>
                    ) : (
                      <div className="line-adjustment-grid">
                        <fieldset>
                          <legend>{copy.lineDiscount}</legend>
                          <select
                            onChange={(event) => setLineDiscount(line.id, { ...lineDiscount, calculationMethod: event.target.value === 'PERCENTAGE' ? 'PERCENTAGE' : 'AMOUNT' })}
                            value={lineDiscount.calculationMethod}
                          >
                            <option value="AMOUNT">{t('amount')}</option>
                            <option value="PERCENTAGE">{t('percentage')}</option>
                          </select>
                          <input min="0" onChange={(event) => setLineDiscount(line.id, { ...lineDiscount, valueText: event.target.value })} placeholder={t('discountValue')} type="number" value={lineDiscount.valueText} />
                          <input onChange={(event) => setLineDiscount(line.id, { ...lineDiscount, reason: event.target.value })} placeholder={t('discountReason')} value={lineDiscount.reason} />
                        </fieldset>
                        <fieldset>
                          <legend>{copy.priceOverride}</legend>
                          <small>{copy.catalogPrice}: {formatMoney(line.unitPrice, workspace.branch.currencyCode, digits)}</small>
                          <input min="0" onChange={(event) => setLineOverride(line.id, { ...lineOverride, priceText: event.target.value })} placeholder={copy.chargedPrice} step={10 ** -digits} type="number" value={lineOverride.priceText} />
                          <input onChange={(event) => setLineOverride(line.id, { ...lineOverride, reason: event.target.value })} placeholder={t('discountReason')} value={lineOverride.reason} />
                        </fieldset>
                        <button className="button-secondary line-options-clear" onClick={() => clearLineOptions(line.id)} type="button">{copy.clearLineOptions}</button>
                      </div>
                    )}
                  </details>
                </article>
              );
            })}
          </div>

          <details className="cart-options">
            <summary>{copy.invoiceDiscount} · {t('saleNotes')}</summary>
            <div className="discount-box">
              <h3>{copy.invoiceDiscount}</h3>
              <select disabled={!canAdjust} onChange={(event) => setDiscount({ ...draft.discount, calculationMethod: event.target.value === 'PERCENTAGE' ? 'PERCENTAGE' : 'AMOUNT' })} value={draft.discount.calculationMethod}>
                <option value="AMOUNT">{t('amount')}</option>
                <option value="PERCENTAGE">{t('percentage')}</option>
              </select>
              <input disabled={!canAdjust} min="0" onChange={(event) => setDiscount({ ...draft.discount, valueText: event.target.value })} placeholder={t('discountValue')} type="number" value={draft.discount.valueText} />
              <input disabled={!canAdjust} onChange={(event) => setDiscount({ ...draft.discount, reason: event.target.value })} placeholder={t('discountReason')} value={draft.discount.reason} />
            </div>
            {!canAdjust && <small>{copy.adjustmentPermission}</small>}
            <label className="notes-field"><span>{t('saleNotes')} · {t('optional')}</span><input onChange={(event) => setNotes(event.target.value)} value={draft.notes} /></label>
          </details>

          {!quote && (
            <button className="button-primary cart-calculate" disabled={!workspace.branch.canCreateSale || draft.lines.length === 0 || isQuoting} onClick={() => void calculateQuote()} type="button">
              {isQuoting ? t('calculatingTotal') : t('calculateTotal')}
            </button>
          )}

          {quote && (
            <div className="quote-panel phase-three-quote">
              <dl className="draft-stats">
                <div><dt>{t('subtotal')}</dt><dd>{formatMoney(quote.totals.grossAmount, currency, digits)}</dd></div>
                <div><dt>{t('discountTotal')}</dt><dd>{formatMoney(quote.totals.discountAmount, currency, digits)}</dd></div>
                <div><dt>{t('tax')}</dt><dd>{formatMoney(quote.totals.taxAmount, currency, digits)}</dd></div>
                <div><dt>{t('rounding')}</dt><dd>{formatMoney(quote.totals.roundingAmount, currency, digits)}</dd></div>
                <div><dt>{t('total')}</dt><dd>{formatMoney(billTotal, currency, digits)}</dd></div>
              </dl>

              {billTotal > 0 && (
                <section className="split-payment-panel">
                  <div className="split-payment-heading">
                    <div><strong>{copy.splitPayment}</strong><small>{payments.length} / 10 {copy.paymentRows}</small></div>
                    <button className="button-secondary" disabled={payments.length >= 10 || workspace.paymentMethods.length === 0} onClick={addPayment} type="button">+ {copy.addPayment}</button>
                  </div>
                  {workspace.paymentMethods.length === 0 && <small className="field-error">{copy.noPaymentMethods}</small>}
                  <div className="split-payment-list">
                    {payments.map((payment, index) => {
                      const method = paymentMethod(payment.salonPaymentMethodId);
                      const rowError = validationAttempted ? paymentError(payment) : null;
                      const amount = safeNumber(payment.amountText);
                      const tender = safeNumber(payment.cashTenderedText);
                      return (
                        <article className={`split-payment-row ${rowError ? 'field-invalid' : ''}`} key={payment.key}>
                          <div className="split-payment-row__heading"><strong>#{index + 1}</strong><button aria-label={copy.removePayment} className="cart-line__remove" disabled={payments.length <= 1} onClick={() => removePayment(payment.key)} type="button">×</button></div>
                          <label><span>{copy.paymentMethod}</span><select onChange={(event) => updatePayment(payment.key, { salonPaymentMethodId: event.target.value })} value={payment.salonPaymentMethodId}>{workspace.paymentMethods.map((item) => <option key={item.salonPaymentMethodId} value={item.salonPaymentMethodId}>{item.name}</option>)}</select></label>
                          <label><span>{copy.paymentAmount}</span><div className="payment-amount-control"><input min="0" onChange={(event) => updatePaymentAmount(payment.key, event.target.value)} step={10 ** -digits} type="number" value={payment.amountText} /><button className="button-secondary" onClick={() => useRemaining(payment.key)} type="button">{copy.useRemaining}</button></div></label>
                          {method?.isCash ? (
                            <label><span>{t('cashTendered')}</span><input min={amount} onChange={(event) => updatePayment(payment.key, { cashTenderedText: event.target.value })} step={10 ** -digits} type="number" value={payment.cashTenderedText} /><small>{t('cashChange')}: {formatMoney(Math.max(tender - amount, 0), currency, digits)}</small></label>
                          ) : (
                            <label><span>{t('externalReference')}</span><input onChange={(event) => updatePayment(payment.key, { externalReference: event.target.value })} value={payment.externalReference} /><small>{t('externalReferenceHint')}</small></label>
                          )}
                          {rowError && <small className="field-error split-payment-row__error">{rowError}</small>}
                        </article>
                      );
                    })}
                  </div>
                  <dl className="payment-balance-summary">
                    <div><dt>{copy.paymentTotal}</dt><dd>{formatMoney(paymentTotal, currency, digits)}</dd></div>
                    <div className={paymentDifference === 0 ? 'is-balanced' : ''}><dt>{paymentDifference >= 0 ? copy.remaining : copy.overpaid}</dt><dd>{formatMoney(Math.abs(paymentDifference), currency, digits)}</dd></div>
                  </dl>
                </section>
              )}

              {isPaymentReviewOpen ? (
                <div className="payment-confirmation">
                  <div><small>{t('paymentReview')}</small><strong>{formatMoney(billTotal, currency, digits)}</strong></div>
                  <div className="payment-confirmation__actions">
                    <button className="button-secondary" disabled={isCompleting} onClick={() => setIsPaymentReviewOpen(false)} type="button">{t('cancel')}</button>
                    <button className="button-primary" disabled={isCompleting} onClick={() => void completeSale()} type="button">{isCompleting ? t('completingSale') : t('confirmPayment')}</button>
                  </div>
                </div>
              ) : (
                <button className="button-primary" disabled={billTotal > 0 && payments.length === 0} onClick={requestPaymentReview} type="button">{copy.reviewAndPay}</button>
              )}
            </div>
          )}
        </aside>
      </main>
    </div>
  );
}

function LoadingWorkspace() {
  const { t } = usePosLocale();
  return <main className="loading-page pos-loading-state" aria-busy="true"><div className="loading-spinner" /><strong>{t('loadingWorkspace')}</strong></main>;
}

function WorkspaceUnavailable({ message, onRetry }: { message: string; onRetry: () => void }) {
  const { t } = usePosLocale();
  return <main className="loading-page"><section className="workspace-error workspace-panel" role="alert"><span>!</span><h2>{t('workspaceUnavailable')}</h2><p>{message}</p><button className="button-primary" onClick={onRetry} type="button">{t('retry')}</button></section></main>;
}

function CompletedSale({ invoice, currencyDigits, onNewBilling }: { invoice: PosInvoice; currencyDigits: number; onNewBilling: () => void }) {
  const { locale, t } = usePosLocale();
  const change = invoice.payments.reduce((total, payment) => total + (payment.cashChangeReturnedAmount ?? 0), 0);
  return (
    <main className="completed-sale workspace-panel">
      <div className="completed-sale__header"><span className="completed-sale__check">✓</span><div><small>{t('saleCompleted')}</small><h2>{invoice.invoice.invoiceNumber}</h2></div></div>
      <div className="receipt-meta"><div><small>{t('customer')}</small><strong>{invoice.invoice.customerDisplayName}</strong></div><div><small>{t('businessDate')}</small><strong>{invoice.invoice.localBusinessDate}</strong></div></div>
      <dl className="draft-stats receipt-summary">
        <div><dt>{t('paidWith')}</dt><dd>{invoice.payments.map((payment) => `${payment.methodName} ${formatMoney(payment.amount, invoice.totals.currencyCode, currencyDigits)}`).join(', ') || '—'}</dd></div>
        <div><dt>{t('subtotal')}</dt><dd>{formatMoney(invoice.totals.grossAmount, invoice.totals.currencyCode, currencyDigits)}</dd></div>
        <div><dt>{t('discountTotal')}</dt><dd>{formatMoney(invoice.totals.discountAmount, invoice.totals.currencyCode, currencyDigits)}</dd></div>
        <div><dt>{t('tax')}</dt><dd>{formatMoney(invoice.totals.taxAmount, invoice.totals.currencyCode, currencyDigits)}</dd></div>
        {change > 0 && <div><dt>{t('changeReturned')}</dt><dd>{formatMoney(change, invoice.totals.currencyCode, currencyDigits)}</dd></div>}
        <div><dt>{t('total')}</dt><dd>{formatMoney(invoice.totals.grandTotalAmount, invoice.totals.currencyCode, currencyDigits)}</dd></div>
      </dl>
      <div className="completed-sale__lines">{invoice.lines.map((line) => <div key={`${line.type}-${line.itemId}`}><span><strong>{locale === 'ar' ? line.nameArabic : line.nameEnglish}</strong><small>{line.quantity} × {formatMoney(line.unitPrice, invoice.totals.currencyCode, currencyDigits)}</small></span><strong>{formatMoney(line.totalAmount, invoice.totals.currencyCode, currencyDigits)}</strong></div>)}</div>
      <div className="completed-actions"><button className="button-secondary" onClick={() => window.print()} type="button">{t('print')}</button><button onClick={onNewBilling} type="button">{t('newBilling')}</button></div>
    </main>
  );
}

function createInitialPayments(quote: PosSaleQuote, methods: PosPaymentMethod[]): PaymentDraft[] {
  if (quote.totals.grandTotalAmount === 0 || methods.length === 0) return [];
  const method = methods[0];
  const amount = quote.totals.grandTotalAmount.toFixed(quote.totals.currencyDecimalDigits);
  return [{
    key: createKey('payment'),
    salonPaymentMethodId: method.salonPaymentMethodId,
    amountText: amount,
    cashTenderedText: method.isCash ? amount : '',
    externalReference: '',
  }];
}

function catalogTypeLabel(type: PosItemType, t: (key: any, values?: Record<string, string | number>) => string): string {
  if (type === 'SERVICE') return t('service');
  if (type === 'PRODUCT') return t('product');
  if (type === 'MEMBERSHIP') return t('membership');
  return t('package');
}

function formatMoney(value: number, currency: string, digits: number): string {
  try {
    return new Intl.NumberFormat(undefined, {
      style: currency ? 'currency' : 'decimal',
      currency: currency || undefined,
      minimumFractionDigits: digits,
      maximumFractionDigits: digits,
    }).format(value);
  } catch {
    return `${currency} ${value.toFixed(digits)}`.trim();
  }
}

function safeNumber(value: string): number {
  const parsed = Number(value);
  return Number.isFinite(parsed) ? parsed : 0;
}

function roundCurrency(value: number, digits: number): number {
  const factor = 10 ** digits;
  return Math.round((value + Number.EPSILON) * factor) / factor;
}

function createKey(prefix: string): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') return crypto.randomUUID();
  return `${prefix}-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

function errorMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiError) {
    const fieldMessage = Object.values(error.fieldErrors).flat()[0];
    return fieldMessage ?? error.message;
  }
  return error instanceof Error ? error.message : fallback;
}

function isAbortError(error: unknown): boolean {
  return error instanceof ApiError && (error.title === 'Request cancelled' || error.status === 0 && error.message.includes('cancelled'));
}

function updateRecord<T extends Record<string, string>>(record: T, key: string, value: string): T {
  if (value) return { ...record, [key]: value };
  return omitKey(record, key);
}

function omitKey<T extends Record<string, unknown>>(record: T, key: string): T {
  const next = { ...record };
  delete next[key];
  return next;
}

function pruneRecord<T extends Record<string, unknown>>(record: T, allowed: Set<string>): T {
  const next = {} as T;
  Object.entries(record).forEach(([key, value]) => {
    if (allowed.has(key)) (next as Record<string, unknown>)[key] = value;
  });
  return next;
}

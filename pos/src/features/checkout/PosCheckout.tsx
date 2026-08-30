import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { ApiError, apiRequest } from '../../core/apiClient';
import { OPEN_POS_TOOLS_EVENT } from '../../core/posEvents';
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
import logoUrl from '../../assets/logo.png';
import { PosSaleProvider, usePosSale } from '../sale/PosSaleProvider';
import { NewCustomerModal, type CreatedCustomer } from './NewCustomerModal';
import { PrintableReceipt } from '../invoices/PrintableReceipt';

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
type BillOptionsDraft = { discount: LineDiscountDraft; notes: string };
type PaymentDraft = {
  key: string;
  salonPaymentMethodId: string;
  amountText: string;
  cashTenderedText: string;
  externalReference: string;
};
type MobileView = 'catalog' | 'cart';
type PhaseThreeCopy = { [K in keyof typeof phaseThreeCopy.en]: string };

const emptyLineDiscount: LineDiscountDraft = { calculationMethod: 'AMOUNT', valueText: '', reason: '' };
const emptyLineOverride: LineOverrideDraft = { priceText: '', reason: '' };

const phaseThreeCopy = {
  en: {
    add: 'Add', all: 'All', appointment: 'Appointment', appointmentDetailsFailed: 'Unable to load appointment details.',
    appointmentHelp: 'Only checked-in or in-service appointments can be billed.', appointmentLoadFailed: 'Appointments are unavailable for this account.',
    appointmentServicesAdded: 'Appointment services were merged. Existing bill items were kept.',
    appointmentCustomerChangeConfirm: 'Attach this appointment and switch the bill customer to {customer}? Existing bill items will be kept.',
    appointmentCustomerConflict: 'This bill contains a membership or package for another customer. Remove it or start a new bill before attaching this appointment.',
    cancel: 'Cancel', cart: 'Cart', catalog: 'Catalog',
    catalogPrice: 'Catalog price', change: 'Change', chargedPrice: 'Charged price', clear: 'Clear', clearLineOptions: 'Clear line options',
    close: 'Close', collectPayment: 'Collect payment', confirmPayment: 'Confirm payment', currentBill: 'Current bill', customer: 'Customer',
    customerDetails: 'Customer details', customerRequiredForBenefits: 'Select a customer before adding a membership or package.',
    customerSearch: 'Search customer', customerSearchFailed: 'Unable to search customers.', customerSearchHint: 'Enter at least 2 characters.',
    customerSearchPlaceholder: 'Name, mobile or customer code', discount: 'Discount', employee: 'Employee',
    employeeLoadFailed: 'Employees are unavailable for this account.', guestDetails: 'Walk-in details', invoiceDiscount: 'Invoice discount',
    invalidDiscount: 'Enter a valid discount.', invalidPrice: 'Enter a valid non-negative price.', items: 'items', lineDiscount: 'Line discount',
    lineOptions: 'More', maxPayments: 'Maximum 10 payment rows are allowed.', membership: 'Memberships', moreOptions: 'Bill options',
    billOptionsIntro: 'Add an invoice-level discount or an internal sale note. Nothing changes until you apply.',
    applyChanges: 'Apply changes', currentBillTotal: 'Current bill total', discountType: 'Discount type', discountValueLabel: 'Discount value',
    discountReasonLabel: 'Discount reason', saleNotesHelp: 'Visible to staff handling this sale. Optional.',
    noAppointment: 'No appointment', noCustomers: 'No matching customers found.', noItems: 'No matching items.',
    noPaymentMethods: 'No payment methods are available.', package: 'Packages', payNow: 'Pay now', paymentAmount: 'Payment amount',
    paymentAmountRequired: 'Enter a positive payment amount.', paymentMethod: 'Payment method',
    paymentReferenceRequired: 'Reference is required for non-cash payment.', paymentRows: 'payment rows', paymentTotal: 'Payment total',
    paymentTotalMismatch: 'Payment total must exactly match the bill total.', priceOverride: 'Price override', product: 'Products',
    reasonRequired: 'Reason is required.', refresh: 'Refresh', remaining: 'Remaining', removePayment: 'Remove payment',
    searchPlaceholder: 'Search services, products, memberships or packages', service: 'Services', simplePayment: 'Simple payment',
    splitPayment: 'Split payment', subtotal: 'Subtotal', tax: 'Tax', total: 'Total', unassigned: 'Unassigned',
    useRemaining: 'Use remaining', useWalkIn: 'Use walk-in', walkInCustomer: 'Walk-in customer', overpaid: 'Overpaid',
    added: 'Added', clearBill: 'Clear current bill', decreaseQuantity: 'Decrease quantity', increaseQuantity: 'Increase quantity',
    itemInCart: 'in cart', removeItem: 'Remove item', stockLimitReached: 'Stock limit reached: only {quantity} available.',
    adjustmentPermission: 'This account cannot apply discounts or price overrides.', cashTenderRequired: 'Cash tender must cover this cash payment.',
    activeRegister: 'Register online', attachAppointment: 'Attach appointment', barcode: 'Barcode', cashier: 'Cashier',
    availableStaff: 'qualified staff', customerCreated: 'Customer created and selected.', days: 'days', holdBill: 'Hold bill', includedServices: 'services included', minutes: 'min', newCustomer: 'New customer', newSale: 'New sale', offline: 'Network unavailable', online: 'Network available', paymentDisabledHint: 'Add an item to enable payment.', salePermissionRequired: 'This register cannot create sales.',
  },
  ar: {
    add: 'إضافة', all: 'الكل', appointment: 'الموعد', appointmentDetailsFailed: 'تعذر تحميل تفاصيل الموعد.',
    appointmentHelp: 'يمكن فوترة المواعيد التي تم تسجيل وصولها أو بدأت خدمتها فقط.', appointmentLoadFailed: 'المواعيد غير متاحة لهذا الحساب.',
    appointmentServicesAdded: 'تم دمج خدمات الموعد مع الاحتفاظ بعناصر الفاتورة الحالية.',
    appointmentCustomerChangeConfirm: 'هل تريد ربط هذا الموعد وتغيير عميل الفاتورة إلى {customer}؟ سيتم الاحتفاظ بالعناصر الحالية.',
    appointmentCustomerConflict: 'تحتوي الفاتورة على عضوية أو باقة لعميل آخر. أزلها أو ابدأ فاتورة جديدة قبل ربط الموعد.',
    cancel: 'إلغاء', cart: 'السلة', catalog: 'الكتالوج',
    catalogPrice: 'سعر الكتالوج', change: 'تغيير', chargedPrice: 'السعر المحصل', clear: 'مسح', clearLineOptions: 'مسح خيارات السطر',
    close: 'إغلاق', collectPayment: 'تحصيل الدفع', confirmPayment: 'تأكيد الدفع', currentBill: 'الفاتورة الحالية', customer: 'العميل',
    customerDetails: 'بيانات العميل', customerRequiredForBenefits: 'اختر عميلاً قبل إضافة عضوية أو باقة.', customerSearch: 'بحث العميل',
    customerSearchFailed: 'تعذر البحث عن العملاء.', customerSearchHint: 'أدخل حرفين على الأقل.',
    customerSearchPlaceholder: 'الاسم أو الهاتف أو رمز العميل', discount: 'الخصم', employee: 'الموظف',
    employeeLoadFailed: 'الموظفون غير متاحين لهذا الحساب.', guestDetails: 'بيانات العميل العابر', invoiceDiscount: 'خصم الفاتورة',
    invalidDiscount: 'أدخل خصماً صالحاً.', invalidPrice: 'أدخل سعراً صالحاً غير سالب.', items: 'عناصر', lineDiscount: 'خصم السطر',
    lineOptions: 'المزيد', maxPayments: 'الحد الأقصى 10 دفعات.', membership: 'العضويات', moreOptions: 'خيارات الفاتورة',
    billOptionsIntro: 'أضف خصماً على مستوى الفاتورة أو ملاحظة داخلية. لن يتغير شيء حتى تضغط تطبيق.',
    applyChanges: 'تطبيق التغييرات', currentBillTotal: 'إجمالي الفاتورة الحالي', discountType: 'نوع الخصم', discountValueLabel: 'قيمة الخصم',
    discountReasonLabel: 'سبب الخصم', saleNotesHelp: 'تظهر للموظفين الذين يتعاملون مع هذه الفاتورة. اختياري.',
    noAppointment: 'بدون موعد', noCustomers: 'لا يوجد عملاء مطابقون.', noItems: 'لا توجد عناصر مطابقة.',
    noPaymentMethods: 'لا توجد طرق دفع متاحة.', package: 'الباقات', payNow: 'ادفع الآن', paymentAmount: 'مبلغ الدفع',
    paymentAmountRequired: 'أدخل مبلغ دفع موجباً.', paymentMethod: 'طريقة الدفع', paymentReferenceRequired: 'المرجع مطلوب للدفع غير النقدي.',
    paymentRows: 'دفعات', paymentTotal: 'إجمالي الدفع', paymentTotalMismatch: 'يجب أن يساوي إجمالي الدفع إجمالي الفاتورة تماماً.',
    priceOverride: 'تعديل السعر', product: 'المنتجات', reasonRequired: 'السبب مطلوب.', refresh: 'تحديث', remaining: 'المتبقي',
    removePayment: 'حذف الدفعة', searchPlaceholder: 'ابحث عن خدمة أو منتج أو عضوية أو باقة', service: 'الخدمات',
    simplePayment: 'دفع بسيط', splitPayment: 'تقسيم الدفع', subtotal: 'المجموع الفرعي', tax: 'الضريبة', total: 'الإجمالي',
    unassigned: 'غير محدد', useRemaining: 'استخدام المتبقي', useWalkIn: 'استخدام عميل عابر', walkInCustomer: 'عميل عابر',
    overpaid: 'الزيادة', added: 'تمت الإضافة', clearBill: 'مسح الفاتورة الحالية', decreaseQuantity: 'تقليل الكمية', increaseQuantity: 'زيادة الكمية',
    itemInCart: 'في السلة', removeItem: 'إزالة العنصر', stockLimitReached: 'تم بلوغ حد المخزون: متاح {quantity} فقط.',
    adjustmentPermission: 'لا يمكن لهذا الحساب تطبيق خصم أو تعديل السعر.',
    cashTenderRequired: 'يجب أن يغطي النقد المستلم مبلغ الدفعة النقدية.',
    activeRegister: 'نقطة البيع متصلة', attachAppointment: 'ربط موعد', barcode: 'الباركود', cashier: 'أمين الصندوق',
    availableStaff: 'موظفون مؤهلون', customerCreated: 'تم إنشاء العميل واختياره.', days: 'يوم', holdBill: 'تعليق الفاتورة', includedServices: 'خدمات مشمولة', minutes: 'دقيقة', newCustomer: 'عميل جديد', newSale: 'فاتورة جديدة', offline: 'الشبكة غير متاحة', online: 'الشبكة متاحة', paymentDisabledHint: 'أضف عنصراً لتفعيل الدفع.', salePermissionRequired: 'لا يمكن لهذا الحساب إنشاء المبيعات.',
  },
} as const;

export function PosCheckout({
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
      <ModernPosWorkspace
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onSwitchBranch={onSwitchBranch}
      />
    </PosSaleProvider>
  );
}

function ModernPosWorkspace({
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
  const appointmentSelectRef = useRef<HTMLSelectElement>(null);
  const profileRef = useRef<HTMLDivElement>(null);
  const billOptionsLauncherRef = useRef<HTMLButtonElement>(null);
  const billOptionsDialogRef = useRef<HTMLElement>(null);
  const appointmentRequestSequenceRef = useRef(0);
  const quoteRequestSequenceRef = useRef(0);
  const saleIdempotencyKeyRef = useRef<string | null>(null);
  const {
    draft, addItem, changeQuantity, removeItem, reconcileCatalog,
    setGuestName, setGuestMobile, setNotes, setDiscount, reset,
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
  const [isCustomerPanelOpen, setIsCustomerPanelOpen] = useState(false);
  const [activeLineId, setActiveLineId] = useState<string | null>(null);
  const [isCartOptionsOpen, setIsCartOptionsOpen] = useState(false);
  const [billOptionsDraft, setBillOptionsDraft] = useState<BillOptionsDraft>(() => ({ discount: { ...draft.discount }, notes: draft.notes }));
  const [billOptionsError, setBillOptionsError] = useState<string | null>(null);
  const [isPaymentOpen, setIsPaymentOpen] = useState(false);
  const [isSplitPaymentOpen, setIsSplitPaymentOpen] = useState(false);
  const [mobileView, setMobileView] = useState<MobileView>('catalog');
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
  const [isProfileOpen, setIsProfileOpen] = useState(false);
  const [isNewCustomerOpen, setIsNewCustomerOpen] = useState(false);
  const [isOnline, setIsOnline] = useState(() => navigator.onLine);
  const [lastAddedItemKey, setLastAddedItemKey] = useState<string | null>(null);
  const [pendingCustomerRequiredItem, setPendingCustomerRequiredItem] = useState<PosCatalogItem | null>(null);

  const currency = quote?.totals.currencyCode ?? workspace?.branch.currencyCode ?? '';
  const digits = quote?.totals.currencyDecimalDigits ?? workspace?.branch.currencyDecimalDigits ?? 2;
  const canAdjust = Boolean(workspace?.branch.canApplyDiscount);
  const canCreateSale = Boolean(workspace?.branch.canCreateSale);
  const canManageCustomers = session.user.permissions.includes('customers.view') && session.user.permissions.includes('customers.manage');
  const defaultWalkIn = !selectedCustomer && (
    draft.guestName.trim() === phaseThreeCopy.en.walkInCustomer ||
    draft.guestName.trim() === phaseThreeCopy.ar.walkInCustomer
  );
  const hasCustomerIdentity = Boolean(selectedCustomer?.id || draft.guestName.trim() || copy.walkInCustomer);
  const hasLineAdjustments = Object.values(lineDiscounts).some((item) => item.valueText.trim()) ||
    Object.values(lineOverrides).some((item) => item.priceText.trim());
  const hasDraftData = Boolean(
    draft.lines.length || (!defaultWalkIn && draft.guestName.trim()) || draft.guestMobile.trim() || draft.notes.trim() ||
    draft.discount.valueText.trim() || selectedCustomer || selectedAppointmentId ||
    Object.values(lineEmployeeIds).some(Boolean) || hasLineAdjustments,
  );
  const paymentTotal = roundCurrency(payments.reduce((total, payment) => total + safeNumber(payment.amountText), 0), digits);
  const billTotal = quote?.totals.grandTotalAmount ?? 0;
  const paymentDifference = roundCurrency(billTotal - paymentTotal, digits);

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

  useEffect(() => {
    const controller = new AbortController();
    void loadWorkspace(controller.signal);
    return () => controller.abort();
  }, [draft.branchId, session.accessToken]);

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
    if (!isProfileOpen) return;
    const closeProfile = (event: MouseEvent | KeyboardEvent) => {
      if (event instanceof KeyboardEvent && event.key !== 'Escape') return;
      if (event instanceof MouseEvent && profileRef.current?.contains(event.target as Node)) return;
      setIsProfileOpen(false);
    };
    document.addEventListener('mousedown', closeProfile);
    document.addEventListener('keydown', closeProfile);
    return () => {
      document.removeEventListener('mousedown', closeProfile);
      document.removeEventListener('keydown', closeProfile);
    };
  }, [isProfileOpen]);

  useEffect(() => {
    if (!isCartOptionsOpen) return;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    const frame = window.requestAnimationFrame(() => {
      const firstField = billOptionsDialogRef.current?.querySelector<HTMLElement>('select:not(:disabled), input:not(:disabled), textarea:not(:disabled)');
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
      const focusable = Array.from(billOptionsDialogRef.current.querySelectorAll<HTMLElement>('button:not(:disabled), select:not(:disabled), input:not(:disabled), textarea:not(:disabled), [tabindex]:not([tabindex="-1"])'));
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
    resetContextState();
  }, [draft.branchId]);

  useEffect(() => {
    if (!selectedCustomer && (!draft.guestName.trim() || defaultWalkIn && draft.guestName.trim() !== copy.walkInCustomer)) {
      setGuestName(copy.walkInCustomer);
    }
  }, [copy.walkInCustomer, defaultWalkIn, draft.branchId, draft.guestName, selectedCustomer?.id]);

  useEffect(() => {
    const ids = new Set(draft.lines.map((line) => line.id));
    setLineEmployeeIds((current) => pruneRecord(current, ids));
    setLineDiscounts((current) => pruneRecord(current, ids));
    setLineOverrides((current) => pruneRecord(current, ids));
    if (activeLineId && !ids.has(activeLineId)) setActiveLineId(null);
  }, [draft.lines, activeLineId]);

  useEffect(() => {
    quoteRequestSequenceRef.current += 1;
    setIsQuoting(false);
    setQuote(null);
    setPayments([]);
    setIsPaymentReviewOpen(false);
    setIsPaymentOpen(false);
    setIsSplitPaymentOpen(false);
    saleIdempotencyKeyRef.current = null;

    if (!workspace || draft.lines.length === 0 || !hasCustomerIdentity) return;
    if (adjustmentErrors().length > 0) return;
    const timer = window.setTimeout(() => void calculateQuote(true), 220);
    return () => window.clearTimeout(timer);
  }, [workspace, draft, selectedCustomer?.id, selectedAppointmentId, lineEmployeeIds, lineDiscounts, lineOverrides]);

  useEffect(() => {
    function focusCatalogSearch(event: KeyboardEvent) {
      const target = event.target as HTMLElement | null;
      const typing = target?.tagName === 'INPUT' || target?.tagName === 'TEXTAREA' || target?.tagName === 'SELECT' || target?.isContentEditable;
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
    setIsLoading(true);
    setError(null);
    try {
      const branchId = encodeURIComponent(draft.branchId);
      const [workspaceResult, catalogResult] = await Promise.all([
        apiRequest<PosWorkspaceResult>(`/api/pos/workspace?branchId=${branchId}`, { signal }, session.accessToken),
        apiRequest<PosCatalogItem[]>(`/api/pos/catalog?branchId=${branchId}&limit=200`, { signal }, session.accessToken),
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
      apiRequest<PosAppointmentPage>(`/api/appointments/?branchId=${branchId}&from=${date}&to=${date}&page=1&pageSize=100`, { signal }, session.accessToken),
      apiRequest<PosEmployeeSummary[]>(`/api/employees/?branchId=${branchId}&includeInactive=false`, { signal }, session.accessToken),
    ]);
    if (signal?.aborted) return;
    const notices: string[] = [];
    if (appointmentResult.status === 'fulfilled') {
      setAppointments([...appointmentResult.value.items].sort((a, b) => a.localStartTime.localeCompare(b.localStartTime)));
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
      const result = await apiRequest<PosCustomerList>(`/api/customers/?page=1&pageSize=10&search=${encodeURIComponent(query)}`, { signal }, session.accessToken);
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
    setPendingCustomerRequiredItem(null);
    setIsCustomerPanelOpen(false);
    setActiveLineId(null);
    setIsCartOptionsOpen(false);
  }

  function selectCustomer(customer: PosCustomerSummary) {
    appointmentRequestSequenceRef.current += 1;
    setIsLoadingAppointmentDetails(false);
    setSelectedCustomer({ id: customer.id, code: customer.code, fullName: customer.fullName, mobile: customer.mobile });
    setSelectedAppointmentId('');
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
    const hasBenefitLines = draft.lines.some((line) => line.type === 'MEMBERSHIP' || line.type === 'PACKAGE');
    if (hasBenefitLines) {
      setError(copy.customerRequiredForBenefits);
      return;
    }
    appointmentRequestSequenceRef.current += 1;
    setIsLoadingAppointmentDetails(false);
    setSelectedCustomer(null);
    setSelectedAppointmentId('');
    setCustomerSearch('');
    setCustomerResults([]);
    setGuestName(copy.walkInCustomer);
    setGuestMobile('');
  }

  async function selectAppointment(appointmentId: string) {
    const requestSequence = ++appointmentRequestSequenceRef.current;
    setContextNotice(null);
    if (!appointmentId) {
      setSelectedAppointmentId('');
      return;
    }

    const previousAppointmentId = selectedAppointmentId;
    const summary = appointments.find((item) => item.id === appointmentId);
    const normalizedGuestMobile = draft.guestMobile.trim();
    const isDifferentCustomer = summary && (selectedCustomer
      ? selectedCustomer.id !== summary.customerId
      : !defaultWalkIn && Boolean(
          normalizedGuestMobile && normalizedGuestMobile !== (summary.customerMobile ?? '').trim() ||
          draft.guestName.trim() && draft.guestName.trim() !== summary.customerDisplayName.trim()
        ));

    if (isDifferentCustomer) {
      const hasBenefitLines = draft.lines.some((line) => line.type === 'MEMBERSHIP' || line.type === 'PACKAGE');
      if (hasBenefitLines) {
        setError(copy.appointmentCustomerConflict);
        return;
      }
      const confirmation = copy.appointmentCustomerChangeConfirm.replace('{customer}', summary.customerDisplayName);
      if (!window.confirm(confirmation)) return;
    }

    setSelectedAppointmentId(appointmentId);
    setIsLoadingAppointmentDetails(true);
    try {
      const details = await apiRequest<PosAppointmentDetails>(`/api/appointments/${encodeURIComponent(appointmentId)}`, {}, session.accessToken);
      if (requestSequence !== appointmentRequestSequenceRef.current) return;
      applyCustomerIdentity(details.customerId, details.customerCode ?? '', details.customerDisplayName, details.customerMobile);
      details.services.forEach((service) => {
        const item = catalog.find((candidate) => candidate.type === 'SERVICE' && candidate.id === service.serviceId);
        if (!item) return;
        const existingLine = draft.lines.find((line) => line.type === 'SERVICE' && line.id === item.id);
        if (!existingLine) addItem(item);
        changeQuantity(item.id, Math.max(existingLine?.quantity ?? 1, service.quantity));
      });
      setLineEmployeeIds((current) => {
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
      if (requestSequence === appointmentRequestSequenceRef.current) {
        setSelectedAppointmentId(previousAppointmentId);
        setContextNotice(errorMessage(caught, copy.appointmentDetailsFailed));
      }
    } finally {
      if (requestSequence === appointmentRequestSequenceRef.current) setIsLoadingAppointmentDetails(false);
    }
  }

  function applyCustomerIdentity(customerId: string | null, code: string, name: string, mobile: string | null) {
    setSelectedCustomer(customerId ? { id: customerId, code, fullName: name, mobile: mobile ?? '' } : null);
    setGuestName(name || copy.walkInCustomer);
    setGuestMobile(mobile ?? '');
    setCustomerSearch('');
    setCustomerResults([]);
  }

  function commitCatalogItem(item: PosCatalogItem) {
    const existingLine = draft.lines.find((line) => line.id === item.id && line.type === item.type);
    const stockMaximum = item.type === 'PRODUCT' && item.trackStock ? Math.max(Math.floor(item.availableQuantity), 0) : null;
    if (stockMaximum != null && (stockMaximum === 0 || Boolean(existingLine && existingLine.quantity >= stockMaximum))) {
      setError(copy.stockLimitReached.replace('{quantity}', String(stockMaximum)));
      return;
    }
    setError(null);
    addItem(item);
    const itemKey = `${item.type}-${item.id}`;
    setLastAddedItemKey(itemKey);
    window.setTimeout(() => setLastAddedItemKey((current) => current === itemKey ? null : current), 900);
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
    if (activeLineId === lineId) setActiveLineId(null);
  }

  function buildSaleRequest(): PhaseThreeSaleRequest {
    const discounts: PhaseThreeSaleRequest['discounts'] = [];
    const invoiceDiscountValue = Number(draft.discount.valueText);
    if (draft.discount.valueText.trim() && Number.isFinite(invoiceDiscountValue) && invoiceDiscountValue > 0) {
      discounts.push({ lineIndex: null, calculationMethod: draft.discount.calculationMethod, value: invoiceDiscountValue, reason: draft.discount.reason.trim() });
    }
    draft.lines.forEach((line, lineIndex) => {
      const lineDiscount = lineDiscounts[line.id];
      const value = Number(lineDiscount?.valueText);
      if (lineDiscount?.valueText.trim() && Number.isFinite(value) && value > 0) {
        discounts.push({ lineIndex, calculationMethod: lineDiscount.calculationMethod, value, reason: lineDiscount.reason.trim() });
      }
    });
    const customerId = selectedCustomer?.id ?? null;
    return {
      branchId: draft.branchId,
      customerId,
      guestName: customerId ? null : draft.guestName.trim() || copy.walkInCustomer,
      guestMobile: customerId ? null : draft.guestMobile.trim() || null,
      appointmentId: selectedAppointmentId || null,
      localBusinessDate: workspace?.branch.todayLocalDate ?? null,
      notes: draft.notes.trim() || null,
      lines: draft.lines.map((line) => {
        const override = lineOverrides[line.id];
        const overrideValue = Number(override?.priceText);
        const hasOverride = Boolean(override?.priceText.trim()) && Number.isFinite(overrideValue) && overrideValue !== line.unitPrice;
        const employeeId = line.type === 'SERVICE' ? lineEmployeeIds[line.id] : null;
        return {
          type: line.type,
          itemId: line.id,
          quantity: line.quantity,
          chargedUnitPrice: hasOverride ? overrideValue : null,
          priceOverrideReason: hasOverride ? override.reason.trim() || null : null,
          notes: null,
          employees: employeeId ? [{ employeeId, isPrimary: true, contributionPercentage: null }] : [],
        };
      }),
      discounts,
    };
  }

  function adjustmentErrors(): string[] {
    const errors: string[] = [];
    if (draft.discount.valueText.trim()) {
      const value = Number(draft.discount.valueText);
      if (!Number.isFinite(value) || value <= 0 || (draft.discount.calculationMethod === 'PERCENTAGE' && value > 100)) errors.push(copy.invalidDiscount);
      if (!draft.discount.reason.trim()) errors.push(copy.reasonRequired);
    }
    draft.lines.forEach((line) => {
      const discount = lineDiscounts[line.id];
      if (discount?.valueText.trim()) {
        const value = Number(discount.valueText);
        if (!Number.isFinite(value) || value <= 0 || (discount.calculationMethod === 'PERCENTAGE' && value > 100)) errors.push(copy.invalidDiscount);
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
      const result = await apiRequest<PosSaleQuote>('/api/pos/quote', { method: 'POST', body: JSON.stringify({ sale: buildSaleRequest() }) }, session.accessToken);
      if (requestSequence !== quoteRequestSequenceRef.current) return;
      setQuote(result);
      setPayments(createInitialPayments(result, workspace.paymentMethods));
      saleIdempotencyKeyRef.current = createKey('pos');
      setError(null);
    } catch (caught: unknown) {
      if (requestSequence !== quoteRequestSequenceRef.current) return;
      setQuote(null);
      setPayments([]);
      setError(errorMessage(caught, t('quoteFailed')));
    } finally {
      if (requestSequence === quoteRequestSequenceRef.current) setIsQuoting(false);
    }
  }

  function updatePayment(key: string, patch: Partial<PaymentDraft>) {
    setPayments((current) => current.map((payment) => {
      if (payment.key !== key) return payment;
      const next = { ...payment, ...patch };
      if (patch.salonPaymentMethodId !== undefined) {
        const method = workspace?.paymentMethods.find((item) => item.salonPaymentMethodId === patch.salonPaymentMethodId);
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
      const shouldFollowAmount = method?.isCash && (!payment.cashTenderedText.trim() || safeNumber(payment.cashTenderedText) === safeNumber(payment.amountText));
      return { ...payment, amountText, cashTenderedText: shouldFollowAmount ? amountText : payment.cashTenderedText };
    }));
  }

  function addPayment() {
    if (!quote || payments.length >= 10 || !workspace?.paymentMethods.length) return;
    const amount = Math.max(paymentDifference, 0);
    const method = workspace.paymentMethods[0];
    setPayments((current) => [...current, {
      key: createKey('payment'),
      salonPaymentMethodId: method.salonPaymentMethodId,
      amountText: amount > 0 ? amount.toFixed(digits) : '',
      cashTenderedText: method.isCash && amount > 0 ? amount.toFixed(digits) : '',
      externalReference: '',
    }]);
    setIsSplitPaymentOpen(true);
  }

  function removePayment(key: string) {
    setPayments((current) => current.filter((payment) => payment.key !== key));
  }

  function useRemaining(key: string) {
    if (!quote) return;
    const otherTotal = payments.filter((payment) => payment.key !== key).reduce((total, payment) => total + safeNumber(payment.amountText), 0);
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
    quote && (billTotal === 0 ? payments.length === 0 : payments.length > 0 && payments.length <= 10 &&
      payments.every((payment) => !paymentError(payment)) && roundCurrency(paymentTotal, digits) === roundCurrency(billTotal, digits)),
  );

  function requestPaymentReview() {
    setValidationAttempted(true);
    if (!allPaymentsValid) {
      setError(paymentDifference !== 0 ? copy.paymentTotalMismatch : payments.map(paymentError).find(Boolean) ?? copy.paymentTotalMismatch);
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
      const result = await apiRequest<PosInvoice>('/api/pos/sales', {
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
      }, session.accessToken);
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
    setPayments([]);
    setCompletedInvoice(null);
    setValidationAttempted(false);
    setIsPaymentReviewOpen(false);
    setIsPaymentOpen(false);
    setError(null);
    setSearch('');
    setTypeFilter('ALL');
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
      if (!Number.isFinite(value) || value <= 0 || (billOptionsDraft.discount.calculationMethod === 'PERCENTAGE' && value > 100)) {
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
      removeCartLine(item.id);
      return;
    }
    const stockMaximum = item.type === 'PRODUCT' && item.trackStock ? Math.max(Math.floor(item.availableQuantity), 0) : null;
    if (stockMaximum === 0) {
      removeCartLine(item.id);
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

  if (isLoading) return <LoadingWorkspace />;
  if (!workspace) return <WorkspaceUnavailable message={error ?? t('catalogLoadFailed')} onRetry={() => void loadWorkspace()} />;
  if (completedInvoice) return <CompletedSale invoice={completedInvoice} onNewBilling={resetSale} session={session} workspace={workspace} />;

  const customerName = selectedCustomer?.fullName || draft.guestName.trim() || copy.walkInCustomer;
  const selectedAppointment = selectableAppointments.find((appointment) => appointment.id === selectedAppointmentId);
  const cashierInitials = session.user.fullName.split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]).join('').toUpperCase();

  return (
    <div className={`modern-pos-shell enterprise-pos-shell mobile-view-${mobileView}`}>
      <aside className="figma-pos-rail" aria-label={locale === 'ar' ? 'تنقل نقطة البيع' : 'POS navigation'}>
        <div className="figma-pos-rail__brand">
          <span aria-hidden="true">K</span>
          <div><strong>SALON POS</strong><small>{workspace.branch.code}</small></div>
        </div>
        <div className="figma-pos-rail__branch">
          <strong>{workspace.branch.name}</strong>
          <small>{workspace.branch.todayLocalDate}</small>
        </div>
        <nav>
          <button className="is-active" onClick={() => setMobileView('catalog')} type="button"><PaymentIcon />{locale === 'ar' ? 'الدفع' : 'Checkout'}</button>
          <button onClick={() => document.querySelector<HTMLButtonElement>('.phase-four-launcher')?.click()} type="button"><SplitIcon />{locale === 'ar' ? 'الفواتير' : 'Invoices'}</button>
          <button onClick={() => window.dispatchEvent(new CustomEvent(OPEN_POS_TOOLS_EVENT, { detail: 'held' }))} type="button"><PauseIcon />{copy.holdBill}</button>
          <button onClick={() => window.dispatchEvent(new CustomEvent(OPEN_POS_TOOLS_EVENT, { detail: 'barcode' }))} type="button"><BarcodeIcon />{copy.barcode}</button>
          <button onClick={() => setIsNewCustomerOpen(true)} type="button"><CustomerIcon />{locale === 'ar' ? 'العملاء' : 'Customers'}</button>
        </nav>
        <div className="figma-pos-rail__shift">
          <small>{locale === 'ar' ? 'الوردية الحالية' : 'CURRENT SHIFT'}</small>
          <strong>{workspace.branch.todayLocalDate}</strong>
          <span>{workspace.branch.code} · {workspace.branch.currencyCode}</span>
          <i><span /></i>
        </div>
        <div className="figma-pos-rail__user"><span>{cashierInitials || 'K'}</span><div><strong>{session.user.fullName}</strong><small>{copy.cashier} · {isOnline ? copy.online : copy.offline}</small></div></div>
      </aside>
      <header className="modern-pos-header enterprise-pos-header">
        <div className="figma-pos-title"><small>{locale === 'ar' ? 'الدفع' : 'CHECKOUT'}</small><strong>{locale === 'ar' ? 'مساحة الدفع الرئيسية' : 'Main Checkout Workspace'}</strong></div>
        <div className="modern-pos-brand enterprise-brand">
          <span className="enterprise-brand__mark"><img src={logoUrl} alt="SALON" /></span>
          <div><strong>SALON</strong><small>Salon POS · {workspace.branch.code}</small></div>
        </div>

        <label className="modern-pos-search">
          <SearchIcon />
          <input aria-label={copy.searchPlaceholder} onChange={(event) => setSearch(event.target.value)} placeholder={copy.searchPlaceholder} ref={searchInputRef} value={search} />
          {search && <button aria-label={copy.clear} onClick={() => setSearch('')} type="button">×</button>}
          <kbd>Ctrl K</kbd>
        </label>

        <div className="modern-pos-session">
          <span className="figma-pos-sync"><i />{locale === 'ar' ? 'متزامن' : 'Synced'}</span>
          <button className="figma-pos-hold" onClick={() => window.dispatchEvent(new CustomEvent(OPEN_POS_TOOLS_EVENT, { detail: 'held' }))} type="button">{copy.holdBill}</button>
          <label className="enterprise-branch-control">
            <span>{t('branch')}</span>
            <select disabled={isSwitchingBranch || session.user.branches.length <= 1} onChange={(event) => void handleBranchChange(event.target.value)} title={`${workspace.branch.code} · ${workspace.branch.name}`} value={session.user.currentBranchId}>
              {session.user.branches.map((branch) => <option key={branch.branchId} value={branch.branchId}>{branch.name}</option>)}
            </select>
          </label>
          {languageControl}
          <div className="enterprise-profile" ref={profileRef}>
            <button aria-controls="enterprise-profile-menu" aria-expanded={isProfileOpen} aria-haspopup="true" aria-label={`${t('cashierProfile')}: ${session.user.fullName}`} className="enterprise-profile__trigger" onClick={() => setIsProfileOpen((current) => !current)} type="button">
              <span>{cashierInitials || 'K'}</span>
              <div><strong>{session.user.fullName}</strong><small>{session.user.roles.join(' · ') || session.user.userType.replaceAll('_', ' ')}</small></div>
              <ChevronIcon />
            </button>
            {isProfileOpen && (
              <section aria-label={t('cashierProfile')} className="enterprise-profile__menu" id="enterprise-profile-menu">
                <div><small>{copy.cashier}</small><strong>{session.user.fullName}</strong><span>{session.user.email}</span></div>
                <div className="enterprise-profile__mobile-controls">
                  <div className={`enterprise-profile__network ${isOnline ? 'is-online' : 'is-offline'}`} role="status">
                    <span aria-hidden="true" />
                    <strong>{isOnline ? copy.online : copy.offline}</strong>
                    <small>{workspace.branch.todayLocalDate}</small>
                  </div>
                  <label>
                    <span>{t('branch')}</span>
                    <select disabled={isSwitchingBranch || session.user.branches.length <= 1} onChange={(event) => void handleBranchChange(event.target.value)} value={session.user.currentBranchId}>
                      {session.user.branches.map((branch) => <option key={branch.branchId} value={branch.branchId}>{branch.code} · {branch.name}</option>)}
                    </select>
                  </label>
                  <div className="enterprise-profile__language">{languageControl}</div>
                </div>
                <button onClick={handleLogout} type="button">{t('logout')}</button>
              </section>
            )}
          </div>
        </div>
      </header>

      {error && <div className="modern-pos-alert" role="alert">{error}</div>}

      <main className="modern-pos-workspace enterprise-pos-workspace">
        <section className="modern-pos-catalog enterprise-pos-catalog">
          <label className="figma-catalog-search">
            <SearchIcon />
            <input aria-label={copy.searchPlaceholder} onChange={(event) => setSearch(event.target.value)} placeholder={copy.searchPlaceholder} value={search} />
            <kbd>F2</kbd>
          </label>
          <nav className="modern-pos-tabs" aria-label={copy.catalog}>
            {([
              ['ALL', copy.all], ['SERVICE', copy.service], ['PRODUCT', copy.product], ['MEMBERSHIP', copy.membership], ['PACKAGE', copy.package],
            ] as const).map(([value, label]) => (
              <button aria-current={typeFilter === value ? 'page' : undefined} key={value} onClick={() => setTypeFilter(value)} type="button">
                <span>{label}</span>
                <small>{value === 'ALL' ? catalog.length : catalog.filter((item) => item.type === value).length}</small>
              </button>
            ))}
            <span className="enterprise-result-count">{filteredCatalog.length} {copy.items}</span>
            <button className="modern-pos-refresh" onClick={() => void loadWorkspace()} type="button">{copy.refresh}</button>
          </nav>

          <div className="modern-pos-catalog-grid enterprise-catalog-grid">
            {filteredCatalog.length === 0 ? (
              <div className="modern-pos-empty"><SearchIcon /><strong>{copy.noItems}</strong><button onClick={() => { setSearch(''); setTypeFilter('ALL'); }} type="button">{copy.clear}</button></div>
            ) : filteredCatalog.map((item) => {
              const stockMaximum = item.type === 'PRODUCT' && item.trackStock ? Math.max(Math.floor(item.availableQuantity), 0) : null;
              const unavailable = stockMaximum === 0;
              const cartLine = draft.lines.find((line) => line.id === item.id && line.type === item.type);
              const itemKey = `${item.type}-${item.id}`;
              const itemName = locale === 'ar' ? item.nameArabic : item.nameEnglish;
              const atStockLimit = Boolean(stockMaximum != null && cartLine && cartLine.quantity >= stockMaximum);
              const addDisabled = unavailable || atStockLimit;
              const availableStaffCount = item.type === 'SERVICE' ? employees.filter((employee) => employee.isActive && employee.isBookable && (employee.skills.length === 0 || employee.skills.some((skill) => skill.isActive && skill.isBookable && skill.serviceId === item.id))).length : 0;
              return (
                <article className={`modern-catalog-card enterprise-catalog-card modern-catalog-card-${item.type.toLowerCase()} ${cartLine ? 'is-in-cart' : ''} ${lastAddedItemKey === itemKey ? 'is-just-added' : ''}`} key={itemKey}>
                  <div className="modern-catalog-card__visual"><CatalogTypeIcon type={item.type} /></div>
                  <div className="modern-catalog-card__body">
                    <small>{catalogTypeLabel(item.type, copy)}</small>
                    <h3 title={itemName}>{itemName}</h3>
                    <p>{item.code}</p>
                    {item.type === 'PRODUCT' && item.trackStock && <em role={atStockLimit ? 'status' : undefined}>{unavailable ? t('outOfStock') : atStockLimit ? copy.stockLimitReached.replace('{quantity}', String(stockMaximum)) : t('available', { quantity: stockMaximum ?? item.availableQuantity })}</em>}
                    <div className="enterprise-card-meta">
                      {item.durationMinutes != null && <span><ClockIcon />{item.durationMinutes} {copy.minutes}</span>}
                      {item.type === 'SERVICE' && availableStaffCount > 0 && <span><CustomerIcon />{availableStaffCount} {copy.availableStaff}</span>}
                      {item.validityDays != null && <span><CalendarIcon />{item.validityDays} {copy.days}</span>}
                      {item.discountPercentage != null && <span><TagIcon />{item.discountPercentage}%</span>}
                      {item.includedServiceCount != null && <span><PackageIcon />{item.includedServiceCount} {copy.includedServices}</span>}
                    </div>
                  </div>
                  {cartLine && <span aria-label={`${cartLine.quantity} ${copy.itemInCart}`} aria-live="polite" className="enterprise-card-quantity">{cartLine.quantity}</span>}
                  <div className="enterprise-catalog-card__footer">
                    <strong>{formatMoney(item.unitPrice, workspace.branch.currencyCode, digits)}</strong>
                    <button aria-label={`${copy.add}: ${itemName}`} disabled={addDisabled} onClick={() => handleAddCatalogItem(item)} title={atStockLimit ? copy.stockLimitReached.replace('{quantity}', String(stockMaximum)) : undefined} type="button"><PlusIcon /><span>{lastAddedItemKey === itemKey ? `${copy.added} · ${cartLine?.quantity ?? 1}` : copy.add}</span></button>
                  </div>
                </article>
              );
            })}
          </div>

          <section className="enterprise-quickbar" aria-label="POS quick actions">
            <div className={`enterprise-register-status ${isOnline ? 'is-online' : 'is-offline'}`}>
              <span />
              <strong>{isOnline ? copy.online : copy.offline}</strong>
              <small>{workspace.branch.todayLocalDate}</small>
            </div>
            <button onClick={() => setIsNewCustomerOpen(true)} type="button"><CustomerIcon />{copy.newCustomer}</button>
            <button onClick={openAppointmentPicker} type="button"><CalendarIcon />{copy.attachAppointment}</button>
            <button onClick={() => window.dispatchEvent(new CustomEvent(OPEN_POS_TOOLS_EVENT, { detail: 'held' }))} type="button"><PauseIcon />{copy.holdBill}</button>
            <button onClick={() => window.dispatchEvent(new CustomEvent(OPEN_POS_TOOLS_EVENT, { detail: 'barcode' }))} type="button"><BarcodeIcon />{copy.barcode}<kbd>Ctrl B</kbd></button>
          </section>
        </section>

        <aside className="modern-pos-cart enterprise-pos-cart">
          <header className="modern-pos-cart__header">
            <div><span className="enterprise-bill-status">{copy.newSale}</span><h2>{copy.currentBill}</h2><small>{workspace.branch.todayLocalDate} · {draft.lines.length} {copy.items}</small></div>
            <button aria-label={copy.clearBill} disabled={!hasDraftData} onClick={handleReset} title={copy.clearBill} type="button">{copy.clear}</button>
          </header>

          <section className="modern-customer-row">
            <span><CustomerIcon /></span>
            <div><strong>{customerName}</strong><small>{selectedAppointment ? `${selectedAppointment.localStartTime.slice(0, 5)} · ${selectedAppointment.appointmentNumber}` : copy.noAppointment}</small></div>
            <button aria-controls="pos-customer-panel" aria-expanded={isCustomerPanelOpen} onClick={() => {
              if (isCustomerPanelOpen) setPendingCustomerRequiredItem(null);
              setIsCustomerPanelOpen((current) => !current);
            }} type="button">{isCustomerPanelOpen ? copy.close : copy.change}</button>
          </section>

          {isCustomerPanelOpen && (
            <section className="modern-customer-drawer" id="pos-customer-panel">
              <label className="modern-customer-search">
                <span>{copy.customerSearch}</span>
                <input onChange={(event) => setCustomerSearch(event.target.value)} placeholder={copy.customerSearchPlaceholder} value={customerSearch} />
                {customerSearch.trim().length < 2 && <small>{copy.customerSearchHint}</small>}
                {isSearchingCustomers && <small>{t('loadingWorkspace')}</small>}
                {customerSearchError && <small className="field-error">{customerSearchError}</small>}
                {customerSearch.trim().length >= 2 && !isSearchingCustomers && customerResults.length === 0 && !customerSearchError && <small>{copy.noCustomers}</small>}
                {customerResults.length > 0 && (
                  <div className="modern-customer-results">
                    {customerResults.map((customer) => <button key={customer.id} onClick={() => selectCustomer(customer)} type="button"><strong>{customer.fullName}</strong><small>{customer.code} · {customer.mobile}</small></button>)}
                  </div>
                )}
              </label>

              {selectedCustomer && <div className="modern-selected-customer"><div><strong>{selectedCustomer.fullName}</strong><small>{selectedCustomer.code} · {selectedCustomer.mobile}</small></div><button onClick={clearCustomerSelection} type="button">{copy.useWalkIn}</button></div>}
              {canManageCustomers && <button className="modern-secondary-button" onClick={() => setIsNewCustomerOpen(true)} type="button"><CustomerIcon />{copy.newCustomer}</button>}

              <label>
                <span>{copy.appointment}</span>
                <select aria-label={copy.appointment} disabled={isLoadingAppointments || isLoadingAppointmentDetails} onChange={(event) => void selectAppointment(event.target.value)} ref={appointmentSelectRef} value={selectedAppointmentId}>
                  <option value="">{copy.noAppointment}</option>
                  {selectableAppointments.map((appointment) => <option key={appointment.id} value={appointment.id}>{appointment.localStartTime.slice(0, 5)} · {appointment.customerDisplayName} · {appointment.appointmentNumber}</option>)}
                </select>
                <small>{copy.appointmentHelp}</small>
              </label>

              <details>
                <summary>{copy.guestDetails}</summary>
                <div className="modern-guest-grid">
                  <label className={validationAttempted && !hasCustomerIdentity ? 'field-invalid' : ''}><span>{t('guestName')}</span><input disabled={Boolean(selectedCustomer)} onChange={(event) => setGuestName(event.target.value)} value={draft.guestName} /></label>
                  <label><span>{t('guestMobile')} · {t('optional')}</span><input disabled={Boolean(selectedCustomer)} inputMode="tel" onChange={(event) => setGuestMobile(event.target.value)} value={draft.guestMobile} /></label>
                </div>
              </details>
              {contextNotice && <small className="modern-context-notice">{contextNotice}</small>}
            </section>
          )}

          <div className="modern-cart-lines enterprise-cart-lines">
            {draft.lines.length === 0 ? (
              <div className="modern-pos-empty modern-cart-empty">
                <CartIcon />
                <strong>{t('emptyCart')}</strong>
                <span>{copy.barcode} · Ctrl B</span>
                <div>
                  <button onClick={() => window.dispatchEvent(new CustomEvent(OPEN_POS_TOOLS_EVENT, { detail: 'barcode' }))} type="button"><BarcodeIcon />{copy.barcode}</button>
                  <button onClick={() => setIsNewCustomerOpen(true)} type="button"><CustomerIcon />{copy.newCustomer}</button>
                </div>
              </div>
            ) : draft.lines.map((line, lineIndex) => {
              const lineDiscount = lineDiscounts[line.id] ?? emptyLineDiscount;
              const lineOverride = lineOverrides[line.id] ?? emptyLineOverride;
              const eligibleEmployees = line.type === 'SERVICE' ? employees.filter((employee) => {
                const activeSkills = employee.skills?.filter((skill) => skill.isActive && skill.isBookable) ?? [];
                return employee.isBookable && (activeSkills.length === 0 || activeSkills.some((skill) => skill.serviceId === line.id));
              }) : [];
              const assignedEmployee = employees.find((employee) => employee.id === lineEmployeeIds[line.id]);
              const quotedLine = quote?.lines[lineIndex];
              const lineName = locale === 'ar' ? line.nameArabic : line.nameEnglish;
              const optionsOpen = activeLineId === line.id;
              const stockMaximum = line.type === 'PRODUCT' && line.trackStock ? Math.max(Math.floor(line.availableQuantity), 0) : undefined;
              const atStockLimit = stockMaximum != null && line.quantity >= stockMaximum;
              return (
                <article className="modern-cart-line enterprise-cart-line phase-three-line" key={`${line.type}-${line.id}`}>
                  <div className="modern-cart-line__main line-main">
                    <div>
                      <strong title={lineName}>{lineName}</strong>
                      <small>{formatMoney(line.unitPrice, workspace.branch.currencyCode, digits)}{quotedLine ? ` · ${formatMoney(quotedLine.totalAmount, currency, digits)}` : ''}</small>
                      {line.type === 'SERVICE' && <span className="enterprise-cart-line__employee">{assignedEmployee ? (locale === 'ar' ? assignedEmployee.nameArabic : assignedEmployee.nameEnglish) : copy.unassigned}</span>}
                    </div>
                    <div className="modern-quantity"><button aria-label={`${copy.decreaseQuantity}: ${lineName}`} onClick={() => changeLineQuantity(line, line.quantity - 1)} type="button">−</button><input aria-label={`${lineName}: ${copy.itemInCart}`} max={stockMaximum} min="1" onChange={(event) => changeLineQuantity(line, Number(event.target.value))} step="1" type="number" value={line.quantity} /><button aria-label={`${copy.increaseQuantity}: ${lineName}`} disabled={atStockLimit} onClick={() => changeLineQuantity(line, line.quantity + 1)} title={atStockLimit ? copy.stockLimitReached.replace('{quantity}', String(stockMaximum)) : undefined} type="button">+</button></div>
                    <button className="modern-remove" aria-label={`${copy.removeItem}: ${lineName}`} onClick={() => removeCartLine(line.id)} type="button">×</button>
                  </div>
                  <button aria-controls={`line-options-${line.type}-${line.id}`} aria-expanded={optionsOpen} aria-label={`${copy.lineOptions}: ${lineName}`} className="enterprise-line-more" onClick={() => setActiveLineId(line.id)} type="button"><span>{copy.lineOptions}</span><ArrowIcon /></button>

                  <section className={`modern-line-options line-adjustments enterprise-line-drawer ${optionsOpen ? 'is-open' : ''}`} aria-hidden={!optionsOpen} id={`line-options-${line.type}-${line.id}`}>
                    <button className="enterprise-drawer-backdrop" aria-label={copy.close} onClick={() => setActiveLineId(null)} type="button" />
                    <aside className="enterprise-drawer-panel" role="dialog" aria-modal="true" aria-label={lineName}>
                      <header><div><small>{catalogTypeLabel(line.type, copy)}</small><h3>{lineName}</h3></div><button aria-label={copy.close} onClick={() => setActiveLineId(null)} type="button">×</button></header>
                      <div className="modern-line-options__content">
                        {line.type === 'SERVICE' && <label className="line-employee-field"><span>{copy.employee}</span><select disabled={isLoadingEmployees} onChange={(event) => setLineEmployee(line.id, event.target.value)} value={lineEmployeeIds[line.id] ?? ''}><option value="">{copy.unassigned}</option>{eligibleEmployees.map((employee) => <option key={employee.id} value={employee.id}>{employee.code} · {locale === 'ar' ? employee.nameArabic : employee.nameEnglish}</option>)}</select></label>}
                        {!canAdjust ? <small>{copy.adjustmentPermission}</small> : <>
                          <fieldset><legend>{copy.lineDiscount}</legend><select onChange={(event) => setLineDiscount(line.id, { ...lineDiscount, calculationMethod: event.target.value === 'PERCENTAGE' ? 'PERCENTAGE' : 'AMOUNT' })} value={lineDiscount.calculationMethod}><option value="AMOUNT">{t('amount')}</option><option value="PERCENTAGE">{t('percentage')}</option></select><input min="0" onChange={(event) => setLineDiscount(line.id, { ...lineDiscount, valueText: event.target.value })} placeholder={t('discountValue')} type="number" value={lineDiscount.valueText} /><input onChange={(event) => setLineDiscount(line.id, { ...lineDiscount, reason: event.target.value })} placeholder={t('discountReason')} value={lineDiscount.reason} /></fieldset>
                          <fieldset><legend>{copy.priceOverride}</legend><small>{copy.catalogPrice}: {formatMoney(line.unitPrice, workspace.branch.currencyCode, digits)}</small><input min="0" onChange={(event) => setLineOverride(line.id, { ...lineOverride, priceText: event.target.value })} placeholder={copy.chargedPrice} step={10 ** -digits} type="number" value={lineOverride.priceText} /><input onChange={(event) => setLineOverride(line.id, { ...lineOverride, reason: event.target.value })} placeholder={t('discountReason')} value={lineOverride.reason} /></fieldset>
                          <button className="modern-secondary-button" onClick={() => clearLineOptions(line.id)} type="button">{copy.clearLineOptions}</button>
                        </>}
                      </div>
                    </aside>
                  </section>
                </article>
              );
            })}
          </div>

          <div className="enterprise-cart-toolbar">
            <button aria-controls="bill-options-dialog" aria-expanded={isCartOptionsOpen} disabled={draft.lines.length === 0} onClick={openBillOptions} ref={billOptionsLauncherRef} type="button"><PlusIcon /><span>{copy.moreOptions}</span></button>
          </div>

          <footer className="modern-cart-summary enterprise-cart-summary">
            <dl>
              <div><dt>{copy.subtotal}</dt><dd>{quote ? formatMoney(quote.totals.grossAmount, currency, digits) : isQuoting ? '…' : '—'}</dd></div>
              <div><dt>{copy.discount}</dt><dd>{quote ? formatMoney(quote.totals.discountAmount, currency, digits) : '—'}</dd></div>
              <div><dt>{copy.tax}</dt><dd>{quote ? formatMoney(quote.totals.taxAmount, currency, digits) : '—'}</dd></div>
              <div><dt>{copy.total}</dt><dd>{quote ? formatMoney(billTotal, currency, digits) : isQuoting ? '…' : '—'}</dd></div>
            </dl>
            <button disabled={!canCreateSale || !quote || isQuoting || draft.lines.length === 0} onClick={() => setIsPaymentOpen(true)} type="button"><span>{isQuoting ? t('calculatingTotal') : copy.payNow}</span><strong>{quote ? formatMoney(billTotal, currency, digits) : ''}</strong><ArrowIcon /></button>
            {draft.lines.length === 0 && <small className="enterprise-payment-hint">{copy.paymentDisabledHint}</small>}
            {draft.lines.length > 0 && !canCreateSale && <small className="enterprise-payment-hint">{copy.salePermissionRequired}</small>}
          </footer>
        </aside>
      </main>

      {isCartOptionsOpen && (
        <div className="enterprise-drawer-shell modern-cart-options bill-options-shell">
          <button className="enterprise-drawer-backdrop" aria-label={copy.close} onClick={closeBillOptions} type="button" />
          <aside aria-label={copy.moreOptions} aria-modal="true" className="enterprise-drawer-panel bill-options-drawer" id="bill-options-dialog" ref={billOptionsDialogRef} role="dialog" tabIndex={-1}>
            <header>
              <div><small>{copy.currentBill}</small><h3>{copy.moreOptions}</h3><p>{copy.billOptionsIntro}</p></div>
              <button aria-label={copy.close} onClick={closeBillOptions} type="button">×</button>
            </header>
            <form onSubmit={(event) => { event.preventDefault(); applyBillOptions(); }}>
              <div className="modern-cart-options__content bill-options-content">
                <section className="bill-options-total" aria-label={copy.currentBillTotal}>
                  <div><span>{copy.currentBillTotal}</span><small>{draft.lines.length} {copy.items}</small></div>
                  <strong>{quote ? formatMoney(billTotal, currency, digits) : '—'}</strong>
                </section>
                <fieldset className="bill-options-card">
                  <legend>{copy.invoiceDiscount}</legend>
                  <label><span>{copy.discountType}</span><select disabled={!canAdjust} onChange={(event) => setBillOptionsDraft((current) => ({ ...current, discount: { ...current.discount, calculationMethod: event.target.value === 'PERCENTAGE' ? 'PERCENTAGE' : 'AMOUNT' } }))} value={billOptionsDraft.discount.calculationMethod}><option value="AMOUNT">{t('amount')}</option><option value="PERCENTAGE">{t('percentage')}</option></select></label>
                  <label><span>{copy.discountValueLabel}</span><input aria-invalid={Boolean(billOptionsError)} disabled={!canAdjust} max={billOptionsDraft.discount.calculationMethod === 'PERCENTAGE' ? 100 : undefined} min="0" onChange={(event) => { setBillOptionsError(null); setBillOptionsDraft((current) => ({ ...current, discount: { ...current.discount, valueText: event.target.value } })); }} placeholder={billOptionsDraft.discount.calculationMethod === 'PERCENTAGE' ? '0–100' : '0.00'} step={10 ** -digits} type="number" value={billOptionsDraft.discount.valueText} /></label>
                  <label className="bill-options-reason"><span>{copy.discountReasonLabel}</span><input aria-invalid={Boolean(billOptionsError)} disabled={!canAdjust} onChange={(event) => { setBillOptionsError(null); setBillOptionsDraft((current) => ({ ...current, discount: { ...current.discount, reason: event.target.value } })); }} placeholder={t('discountReason')} value={billOptionsDraft.discount.reason} /></label>
                  {!canAdjust && <small className="bill-options-permission">{copy.adjustmentPermission}</small>}
                  {billOptionsError && <small className="field-error bill-options-error" role="alert">{billOptionsError}</small>}
                </fieldset>
                <label className="bill-options-notes"><span>{t('saleNotes')} · {t('optional')}</span><textarea onChange={(event) => setBillOptionsDraft((current) => ({ ...current, notes: event.target.value }))} placeholder={copy.saleNotesHelp} rows={4} value={billOptionsDraft.notes} /><small>{copy.saleNotesHelp}</small></label>
              </div>
              <footer className="bill-options-actions"><button onClick={closeBillOptions} type="button">{copy.cancel}</button><button type="submit">{copy.applyChanges}</button></footer>
            </form>
          </aside>
        </div>
      )}

      {isPaymentOpen && quote && (
        <div className="modern-payment-overlay" role="dialog" aria-modal="true" aria-label={copy.collectPayment}>
          <button className="modern-payment-backdrop" aria-label={copy.close} onClick={() => setIsPaymentOpen(false)} type="button" />
          <section className="modern-payment-modal">
            <header><div><small>{copy.collectPayment}</small><h2>{formatMoney(billTotal, currency, digits)}</h2></div><button aria-label={copy.close} onClick={() => setIsPaymentOpen(false)} type="button">×</button></header>
            {workspace.paymentMethods.length === 0 ? <small className="field-error">{copy.noPaymentMethods}</small> : (
              <div className="modern-payment-methods">
                {workspace.paymentMethods.map((method) => <button aria-pressed={payments[0]?.salonPaymentMethodId === method.salonPaymentMethodId} key={method.salonPaymentMethodId} onClick={() => payments[0] && updatePayment(payments[0].key, { salonPaymentMethodId: method.salonPaymentMethodId })} type="button"><PaymentIcon /><span>{method.name}</span></button>)}
              </div>
            )}
            <button className="modern-split-toggle" onClick={() => setIsSplitPaymentOpen((current) => !current)} type="button"><SplitIcon /><span>{isSplitPaymentOpen ? copy.simplePayment : copy.splitPayment}</span></button>
            <div className={`modern-payment-list split-payment-panel ${isSplitPaymentOpen ? 'is-split' : ''}`}>
              {payments.map((payment, index) => {
                if (!isSplitPaymentOpen && index > 0) return null;
                const method = paymentMethod(payment.salonPaymentMethodId);
                const rowError = validationAttempted ? paymentError(payment) : null;
                const amount = safeNumber(payment.amountText);
                const tender = safeNumber(payment.cashTenderedText);
                return (
                  <article className={`split-payment-row ${rowError ? 'field-invalid' : ''}`} key={payment.key}>
                    <div className="modern-payment-row-heading"><strong>#{index + 1}</strong>{isSplitPaymentOpen && <button disabled={payments.length <= 1} onClick={() => removePayment(payment.key)} type="button">×</button>}</div>
                    <label><span>{copy.paymentMethod}</span><select onChange={(event) => updatePayment(payment.key, { salonPaymentMethodId: event.target.value })} value={payment.salonPaymentMethodId}>{workspace.paymentMethods.map((item) => <option key={item.salonPaymentMethodId} value={item.salonPaymentMethodId}>{item.name}</option>)}</select></label>
                    <label><span>{copy.paymentAmount}</span><div className="modern-payment-amount"><input min="0" onChange={(event) => updatePaymentAmount(payment.key, event.target.value)} step={10 ** -digits} type="number" value={payment.amountText} />{isSplitPaymentOpen && <button onClick={() => useRemaining(payment.key)} type="button">{copy.useRemaining}</button>}</div></label>
                    {method?.isCash ? <label><span>{t('cashTendered')}</span><input min={amount} onChange={(event) => updatePayment(payment.key, { cashTenderedText: event.target.value })} step={10 ** -digits} type="number" value={payment.cashTenderedText} /><small>{t('cashChange')}: {formatMoney(Math.max(tender - amount, 0), currency, digits)}</small></label> : <label><span>{t('externalReference')}</span><input onChange={(event) => updatePayment(payment.key, { externalReference: event.target.value })} value={payment.externalReference} /></label>}
                    {rowError && <small className="field-error">{rowError}</small>}
                  </article>
                );
              })}
            </div>
            {isSplitPaymentOpen && <button className="modern-add-payment" disabled={payments.length >= 10} onClick={addPayment} type="button">+ {copy.splitPayment}</button>}
            <dl className="modern-payment-balance"><div><dt>{copy.paymentTotal}</dt><dd>{formatMoney(paymentTotal, currency, digits)}</dd></div><div><dt>{paymentDifference >= 0 ? copy.remaining : copy.overpaid}</dt><dd>{formatMoney(Math.abs(paymentDifference), currency, digits)}</dd></div></dl>
            {isPaymentReviewOpen ? (
              <div className="modern-payment-confirm"><p>{t('paymentReview')}</p><div><button onClick={() => setIsPaymentReviewOpen(false)} type="button">{copy.cancel}</button><button disabled={isCompleting || !canCreateSale} onClick={() => void completeSale()} type="button">{isCompleting ? t('completingSale') : copy.confirmPayment}</button></div></div>
            ) : (
              <button className="modern-confirm-payment" disabled={billTotal > 0 && payments.length === 0} onClick={requestPaymentReview} type="button"><span>{copy.confirmPayment}</span><strong>{formatMoney(billTotal, currency, digits)}</strong></button>
            )}
          </section>
        </div>
      )}

      <nav className="modern-mobile-tabs" aria-label="POS mobile view">
        <button aria-current={mobileView === 'catalog' ? 'page' : undefined} onClick={() => setMobileView('catalog')} type="button"><SearchIcon /><span>{copy.catalog}</span></button>
        <button aria-current={mobileView === 'cart' ? 'page' : undefined} onClick={() => setMobileView('cart')} type="button"><CartIcon /><span>{copy.cart}</span>{draft.lines.length > 0 && <small>{draft.lines.length}</small>}</button>
      </nav>

      {isNewCustomerOpen && (
        <NewCustomerModal
          accessToken={session.accessToken}
          canManage={canManageCustomers}
          locale={locale}
          maxDate={workspace.branch.todayLocalDate}
          onClose={() => {
            setIsNewCustomerOpen(false);
            setPendingCustomerRequiredItem(null);
          }}
          onCreated={handleCreatedCustomer}
        />
      )}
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

function CompletedSale({ invoice, onNewBilling, session, workspace }: { invoice: PosInvoice; onNewBilling: () => void; session: PosSession; workspace: PosWorkspaceResult }) {
  const { locale, t } = usePosLocale();
  return (
    <main className="completed-sale workspace-panel">
      <div className="completed-sale__header"><span className="completed-sale__check">✓</span><div><small>{t('saleCompleted')}</small><h2>{invoice.invoice.invoiceNumber}</h2></div></div>
      <PrintableReceipt cashierName={session.user.fullName} invoice={invoice} locale={locale} workspace={workspace} />
      <div className="completed-actions"><button className="button-secondary" onClick={() => window.print()} type="button">{t('print')}</button><button onClick={onNewBilling} type="button">{t('newBilling')}</button></div>
    </main>
  );
}

function createInitialPayments(quote: PosSaleQuote, methods: PosPaymentMethod[]): PaymentDraft[] {
  if (quote.totals.grandTotalAmount === 0 || methods.length === 0) return [];
  const method = methods[0];
  const amount = quote.totals.grandTotalAmount.toFixed(quote.totals.currencyDecimalDigits);
  return [{ key: createKey('payment'), salonPaymentMethodId: method.salonPaymentMethodId, amountText: amount, cashTenderedText: method.isCash ? amount : '', externalReference: '' }];
}

function catalogTypeLabel(type: PosItemType, copy: PhaseThreeCopy): string {
  if (type === 'SERVICE') return copy.service;
  if (type === 'PRODUCT') return copy.product;
  if (type === 'MEMBERSHIP') return copy.membership;
  return copy.package;
}

function CatalogTypeIcon({ type }: { type: PosItemType }) {
  if (type === 'SERVICE') return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="m4 19 6-6m4-4 6-6M8 5a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0Zm13 14a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0ZM8 19l12-12M4 3l7 7" /></svg>;
  if (type === 'PRODUCT') return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M7 7h10l1 14H6L7 7Zm3 0V5a2 2 0 0 1 4 0v2" /></svg>;
  if (type === 'MEMBERSHIP') return <svg aria-hidden="true" viewBox="0 0 24 24"><rect x="3" y="5" width="18" height="14" rx="3" /><path d="M7 10h4m-4 4h7m3-4h.01" /></svg>;
  return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M4 8h16v12H4V8Zm-1-4h18v4H3V4Zm9 4v12M9 4c0 2 1 4 3 4m3-4c0 2-1 4-3 4" /></svg>;
}

function formatMoney(value: number, currency: string, digits: number): string {
  try {
    return new Intl.NumberFormat(undefined, { style: currency ? 'currency' : 'decimal', currency: currency || undefined, minimumFractionDigits: digits, maximumFractionDigits: digits }).format(value);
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

function SearchIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><circle cx="11" cy="11" r="6" /><path d="m16 16 4 4" /></svg>; }
function CartIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M4 5h2l2 10h9l2-7H7" /><circle cx="10" cy="19" r="1" /><circle cx="17" cy="19" r="1" /></svg>; }
function CustomerIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><circle cx="12" cy="8" r="4" /><path d="M4 21c.6-4.2 3.2-6 8-6s7.4 1.8 8 6" /></svg>; }
function PlusIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M12 5v14M5 12h14" /></svg>; }
function ArrowIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="m9 5 7 7-7 7" /></svg>; }
function PaymentIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><rect x="3" y="5" width="18" height="14" rx="2" /><path d="M3 10h18M7 15h3" /></svg>; }
function SplitIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M6 5v4c0 2 1 3 3 3h6c2 0 3 1 3 3v4" /><path d="m15 16 3 3 3-3M18 5v3" /></svg>; }
function BarcodeIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M4 5v14M7 5v14M11 5v14M14 5v14M18 5v14M20 5v14" /></svg>; }
function PauseIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><rect x="6" y="5" width="4" height="14" rx="1" /><rect x="14" y="5" width="4" height="14" rx="1" /></svg>; }
function CalendarIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><rect x="3" y="5" width="18" height="16" rx="2" /><path d="M8 3v4m8-4v4M3 10h18m-13 4h3m2 0h3" /></svg>; }
function ChevronIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="m7 9 5 5 5-5" /></svg>; }
function ClockIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><circle cx="12" cy="12" r="9" /><path d="M12 7v5l3 2" /></svg>; }
function TagIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M4 4h7l9 9-7 7-9-9V4Z" /><circle cx="8" cy="8" r="1" /></svg>; }
function PackageIcon() { return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M4 8h16v12H4V8Zm-1-4h18v4H3V4Zm9 4v12" /></svg>; }

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';

export type PosLocale = 'en' | 'ar';
type TranslationValues = Record<string, string | number>;

const translations = {
  en: {
    appName: 'Kaifac Salon',
    pointOfSale: 'Point of Sale',
    authorizedAccount: 'Sign in with an authorized branch account.',
    emailOrPhone: 'Email or phone',
    password: 'Password',
    signingIn: 'Signing in…',
    openPos: 'Open POS',
    unableToSignIn: 'Unable to sign in to the POS.',
    language: 'Language',
    english: 'English',
    arabic: 'Arabic',
    verifyingSession: 'Verifying secure POS session…',
    restoreSessionFailed: 'Unable to restore the POS session.',
    sessionExpired: 'Your POS session expired. Sign in again.',
    permissionRequired: 'POS permission required',
    permissionRequiredDetail: 'This account does not have POS access for the current branch.',
    logout: 'Log out',
    ownerRole: 'Owner',
    adminRole: 'Admin',
    branchManagerRole: 'Branch manager',
    receptionistRole: 'Receptionist',
    employeeRole: 'Employee',
    newSale: 'New sale',
    branch: 'Branch',
    connected: 'Connected',
    refresh: 'Refresh',
    loadingWorkspace: 'Loading the POS workspace…',
    retry: 'Try again',
    searchCatalog: 'Search service, product, membership or package',
    all: 'All',
    service: 'Services',
    product: 'Products',
    membership: 'Memberships',
    package: 'Packages',
    noItems: 'No catalog items match this search.',
    available: '{quantity} available',
    outOfStock: 'Out of stock',
    add: 'Add',
    guestDetails: 'Guest details',
    guestName: 'Guest name',
    guestMobile: 'Mobile number',
    saleNotes: 'Sale notes',
    optional: 'Optional',
    cart: 'Current bill',
    clear: 'Clear',
    clearDraftConfirm: 'Clear the current bill?',
    logoutDraftConfirm: 'This bill is not empty. Log out and discard it?',
    emptyCart: 'Add an item from the catalog to start billing.',
    quantity: 'Quantity',
    remove: 'Remove',
    discount: 'Discount',
    discountType: 'Discount type',
    amount: 'Amount',
    percentage: 'Percentage',
    discountValue: 'Value',
    discountReason: 'Reason',
    clearDiscount: 'Clear discount',
    calculateTotal: 'Calculate total',
    calculatingTotal: 'Calculating…',
    quoteStale: 'The bill changed. Recalculate the server total.',
    subtotal: 'Subtotal',
    discountTotal: 'Discount',
    taxable: 'Taxable',
    tax: 'Tax',
    rounding: 'Rounding',
    total: 'Total',
    payment: 'Payment',
    method: 'Payment method',
    cashTendered: 'Cash tendered',
    externalReference: 'Payment reference',
    externalReferenceHint: 'Required for non-cash payments.',
    completeSale: 'Complete sale',
    completingSale: 'Completing sale…',
    cannotCreateSale: 'This account cannot create sales at this branch.',
    saleCompleted: 'Sale completed',
    invoice: 'Invoice',
    status: 'Status',
    settlement: 'Settlement',
    paidWith: 'Paid with',
    cashChange: 'Cash change',
    newBilling: 'Start new bill',
    print: 'Print receipt',
    serverTotals: 'Prices, tax, discount, stock and payment are validated by the server.',
    catalogLoadFailed: 'Unable to load the POS workspace.',
    quoteFailed: 'Unable to calculate the bill total.',
    saleFailed: 'Unable to complete the sale.',
    walkIn: 'Walk-in guest',
  },
  ar: {
    appName: 'صالون كيفك',
    pointOfSale: 'نقطة البيع',
    authorizedAccount: 'سجّل الدخول بحساب فرع مخوّل.',
    emailOrPhone: 'البريد الإلكتروني أو الهاتف',
    password: 'كلمة المرور',
    signingIn: 'جارٍ تسجيل الدخول…',
    openPos: 'فتح نقطة البيع',
    unableToSignIn: 'تعذّر تسجيل الدخول إلى نقطة البيع.',
    language: 'اللغة',
    english: 'الإنجليزية',
    arabic: 'العربية',
    verifyingSession: 'جارٍ التحقق من جلسة نقطة البيع الآمنة…',
    restoreSessionFailed: 'تعذّرت استعادة جلسة نقطة البيع.',
    sessionExpired: 'انتهت جلسة نقطة البيع. سجّل الدخول مرة أخرى.',
    permissionRequired: 'صلاحية نقطة البيع مطلوبة',
    permissionRequiredDetail: 'لا يملك هذا الحساب صلاحية نقطة البيع للفرع الحالي.',
    logout: 'تسجيل الخروج',
    ownerRole: 'المالك',
    adminRole: 'المسؤول',
    branchManagerRole: 'مدير الفرع',
    receptionistRole: 'موظف الاستقبال',
    employeeRole: 'الموظف',
    newSale: 'بيع جديد',
    branch: 'الفرع',
    connected: 'متصل',
    refresh: 'تحديث',
    loadingWorkspace: 'جارٍ تحميل مساحة نقطة البيع…',
    retry: 'إعادة المحاولة',
    searchCatalog: 'ابحث عن خدمة أو منتج أو عضوية أو باقة',
    all: 'الكل',
    service: 'الخدمات',
    product: 'المنتجات',
    membership: 'العضويات',
    package: 'الباقات',
    noItems: 'لا توجد عناصر مطابقة للبحث.',
    available: '{quantity} متاح',
    outOfStock: 'نفدت الكمية',
    add: 'إضافة',
    guestDetails: 'بيانات العميل',
    guestName: 'اسم العميل',
    guestMobile: 'رقم الهاتف',
    saleNotes: 'ملاحظات البيع',
    optional: 'اختياري',
    cart: 'الفاتورة الحالية',
    clear: 'مسح',
    clearDraftConfirm: 'هل تريد مسح الفاتورة الحالية؟',
    logoutDraftConfirm: 'الفاتورة غير فارغة. هل تريد تسجيل الخروج وحذفها؟',
    emptyCart: 'أضف عنصراً من الكتالوج لبدء الفوترة.',
    quantity: 'الكمية',
    remove: 'حذف',
    discount: 'الخصم',
    discountType: 'نوع الخصم',
    amount: 'مبلغ',
    percentage: 'نسبة مئوية',
    discountValue: 'القيمة',
    discountReason: 'السبب',
    clearDiscount: 'مسح الخصم',
    calculateTotal: 'حساب الإجمالي',
    calculatingTotal: 'جارٍ الحساب…',
    quoteStale: 'تغيّرت الفاتورة. أعد حساب إجمالي الخادم.',
    subtotal: 'المجموع الفرعي',
    discountTotal: 'الخصم',
    taxable: 'الخاضع للضريبة',
    tax: 'الضريبة',
    rounding: 'التقريب',
    total: 'الإجمالي',
    payment: 'الدفع',
    method: 'طريقة الدفع',
    cashTendered: 'النقد المستلم',
    externalReference: 'مرجع الدفع',
    externalReferenceHint: 'مطلوب للمدفوعات غير النقدية.',
    completeSale: 'إتمام البيع',
    completingSale: 'جارٍ إتمام البيع…',
    cannotCreateSale: 'لا يمكن لهذا الحساب إنشاء مبيعات في هذا الفرع.',
    saleCompleted: 'تمت عملية البيع',
    invoice: 'الفاتورة',
    status: 'الحالة',
    settlement: 'التسوية',
    paidWith: 'طريقة الدفع',
    cashChange: 'الباقي النقدي',
    newBilling: 'بدء فاتورة جديدة',
    print: 'طباعة الإيصال',
    serverTotals: 'يتحقق الخادم من الأسعار والضريبة والخصم والمخزون والدفع.',
    catalogLoadFailed: 'تعذّر تحميل مساحة نقطة البيع.',
    quoteFailed: 'تعذّر حساب إجمالي الفاتورة.',
    saleFailed: 'تعذّر إتمام عملية البيع.',
    walkIn: 'عميل عابر',
  },
} as const;

type TranslationKey = keyof typeof translations.en;
interface LocaleContextValue {
  locale: PosLocale;
  direction: 'ltr' | 'rtl';
  setLocale: (locale: PosLocale) => void;
  t: (key: TranslationKey, values?: TranslationValues) => string;
}

const LocaleContext = createContext<LocaleContextValue | null>(null);
const storageKey = 'kaifac.pos.locale';

function readInitialLocale(): PosLocale {
  try {
    const saved = localStorage.getItem(storageKey);
    if (saved === 'ar' || saved === 'en') return saved;
  } catch {
    // Restricted browser storage does not block language selection.
  }
  return navigator.language.toLowerCase().startsWith('ar') ? 'ar' : 'en';
}

function interpolate(template: string, values?: TranslationValues): string {
  if (!values) return template;
  return template.replace(/\{(\w+)\}/g, (match, key: string) =>
    Object.prototype.hasOwnProperty.call(values, key) ? String(values[key]) : match,
  );
}

export function PosLocaleProvider({ children }: { children: ReactNode }) {
  const [locale, setLocale] = useState<PosLocale>(readInitialLocale);
  const direction = locale === 'ar' ? 'rtl' : 'ltr';

  useEffect(() => {
    document.documentElement.lang = locale;
    document.documentElement.dir = direction;
    try {
      localStorage.setItem(storageKey, locale);
    } catch {
      // The in-memory language choice remains usable.
    }
  }, [direction, locale]);

  const translate = useCallback((key: TranslationKey, values?: TranslationValues) =>
    interpolate(translations[locale][key], values), [locale]);
  const value = useMemo<LocaleContextValue>(() => ({
    locale,
    direction,
    setLocale,
    t: translate,
  }), [direction, locale, translate]);

  return <LocaleContext.Provider value={value}>{children}</LocaleContext.Provider>;
}

export function usePosLocale(): LocaleContextValue {
  const value = useContext(LocaleContext);
  if (!value) throw new Error('usePosLocale must be used inside PosLocaleProvider.');
  return value;
}

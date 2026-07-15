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

interface LocaleContextValue {
  locale: PosLocale;
  direction: 'ltr' | 'rtl';
  setLocale: (locale: PosLocale) => void;
  t: (key: TranslationKey, values?: TranslationValues) => string;
}

const storageKey = 'kaifac.pos.locale';

const translations = {
  en: {
    appName: 'Keifac Salon',
    pointOfSale: 'Point of Sale',
    authorizedAccount: 'Sign in with an authorized branch user account.',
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
    permissionRequiredDetail: 'This account does not have the pos.view permission for the current session.',
    logout: 'Log out',
    newSale: 'New sale',
    branchContext: 'Branch context: {branchId}',
    customerCatalog: 'Customer and catalog',
    buildSale: 'Build the sale',
    searchLabel: 'Search customer, service or product',
    searchPlaceholder: 'Search activates after the POS catalog API is available',
    searchDeferred: 'Customer, service, product and barcode search is not active in the Phase 1 foundation.',
    customer: 'Customer',
    customerBoundary: 'Customer search and walk-in selection boundary.',
    services: 'Services',
    servicesBoundary: 'Service selection and employee assignment boundary.',
    products: 'Products',
    productsBoundary: 'Product and barcode lookup boundary.',
    scanner: 'Scanner',
    scannerBoundary: 'Hardware adapter is isolated from React components.',
    serverCart: 'Server-authoritative cart',
    currentDraft: 'Current draft',
    clear: 'Clear',
    clearDraftConfirm: 'Clear the current POS draft?',
    logoutDraftConfirm: 'This POS draft is not empty. Log out and discard it?',
    walkIn: 'Walk-in / not selected',
    serviceLines: 'Service lines',
    productLines: 'Product lines',
    payments: 'Payments',
    trustedTotalsNotice: 'The browser does not finalize trusted totals. Price, tax, discount permission, stock, loyalty, packages, payment and commission will be validated by one backend transaction.',
    completeAfterApi: 'Complete sale after POS API',
    foundationReady: 'Foundation ready · business API deferred',
    ownerRole: 'Owner',
    adminRole: 'Admin',
    branchManagerRole: 'Branch manager',
    receptionistRole: 'Receptionist',
    employeeRole: 'Employee',
  },
  ar: {
    appName: 'صالون كيفاك',
    pointOfSale: 'نقطة البيع',
    authorizedAccount: 'سجّل الدخول باستخدام حساب مستخدم معتمد للفرع.',
    emailOrPhone: 'البريد الإلكتروني أو الهاتف',
    password: 'كلمة المرور',
    signingIn: 'جارٍ تسجيل الدخول…',
    openPos: 'فتح نقطة البيع',
    unableToSignIn: 'تعذر تسجيل الدخول إلى نقطة البيع.',
    language: 'اللغة',
    english: 'الإنجليزية',
    arabic: 'العربية',
    verifyingSession: 'جارٍ التحقق من جلسة نقطة البيع الآمنة…',
    restoreSessionFailed: 'تعذر استعادة جلسة نقطة البيع.',
    sessionExpired: 'انتهت جلسة نقطة البيع. سجّل الدخول مرة أخرى.',
    permissionRequired: 'صلاحية نقطة البيع مطلوبة',
    permissionRequiredDetail: 'لا يملك هذا الحساب صلاحية pos.view في الجلسة الحالية.',
    logout: 'تسجيل الخروج',
    newSale: 'عملية بيع جديدة',
    branchContext: 'سياق الفرع: {branchId}',
    customerCatalog: 'العميل والكتالوج',
    buildSale: 'إنشاء عملية البيع',
    searchLabel: 'البحث عن عميل أو خدمة أو منتج',
    searchPlaceholder: 'سيعمل البحث بعد توفر واجهة كتالوج نقطة البيع',
    searchDeferred: 'بحث العملاء والخدمات والمنتجات والباركود غير مفعّل في أساس المرحلة الأولى.',
    customer: 'العميل',
    customerBoundary: 'حدود البحث عن العميل واختيار العميل العابر.',
    services: 'الخدمات',
    servicesBoundary: 'حدود اختيار الخدمة وتعيين الموظف.',
    products: 'المنتجات',
    productsBoundary: 'حدود البحث عن المنتج والباركود.',
    scanner: 'الماسح',
    scannerBoundary: 'محول الأجهزة معزول عن مكونات React.',
    serverCart: 'سلة يتحكم بها الخادم',
    currentDraft: 'المسودة الحالية',
    clear: 'مسح',
    clearDraftConfirm: 'هل تريد مسح مسودة نقطة البيع الحالية؟',
    logoutDraftConfirm: 'مسودة نقطة البيع ليست فارغة. هل تريد تسجيل الخروج والتخلي عنها؟',
    walkIn: 'عميل عابر / غير محدد',
    serviceLines: 'بنود الخدمات',
    productLines: 'بنود المنتجات',
    payments: 'المدفوعات',
    trustedTotalsNotice: 'لا يعتمد المتصفح الإجماليات النهائية. سيتحقق الخادم من السعر والضريبة وصلاحية الخصم والمخزون والولاء والباقات والدفع والعمولة داخل معاملة واحدة.',
    completeAfterApi: 'إكمال البيع بعد توفر واجهة نقطة البيع',
    foundationReady: 'الأساس جاهز · واجهة الأعمال مؤجلة',
    ownerRole: 'المالك',
    adminRole: 'مسؤول',
    branchManagerRole: 'مدير فرع',
    receptionistRole: 'موظف استقبال',
    employeeRole: 'موظف',
  },
} as const;

type TranslationKey = keyof typeof translations.en;

const LocaleContext = createContext<LocaleContextValue | null>(null);

function readInitialLocale(): PosLocale {
  try {
    const saved = localStorage.getItem(storageKey);
    if (saved === 'ar' || saved === 'en') return saved;
  } catch {
    // Browser storage may be unavailable in restricted contexts.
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
  const [locale, setLocaleState] = useState<PosLocale>(readInitialLocale);
  const direction = locale === 'ar' ? 'rtl' : 'ltr';

  useEffect(() => {
    try {
      localStorage.setItem(storageKey, locale);
    } catch {
      // Language switching still works in memory when persistence is blocked.
    }
    document.documentElement.lang = locale;
    document.documentElement.dir = direction;
  }, [direction, locale]);

  const setLocale = useCallback((nextLocale: PosLocale) => {
    setLocaleState(nextLocale);
  }, []);

  const t = useCallback(
    (key: TranslationKey, values?: TranslationValues) =>
      interpolate(translations[locale][key], values),
    [locale],
  );

  const value = useMemo<LocaleContextValue>(
    () => ({ locale, direction, setLocale, t }),
    [direction, locale, setLocale, t],
  );

  return <LocaleContext.Provider value={value}>{children}</LocaleContext.Provider>;
}

export function usePosLocale(): LocaleContextValue {
  const value = useContext(LocaleContext);
  if (!value) throw new Error('usePosLocale must be used inside PosLocaleProvider.');
  return value;
}

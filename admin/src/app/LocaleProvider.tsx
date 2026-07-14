import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react';

export type AdminLocale = 'en' | 'ar';

type TranslationValues = Record<string, string | number>;

interface LocaleContextValue {
  locale: AdminLocale;
  direction: 'ltr' | 'rtl';
  setLocale: (locale: AdminLocale) => void;
  t: (source: string, values?: TranslationValues) => string;
}

const storageKey = 'kaifac.admin.locale';

const arabic: Record<string, string> = {
  'English': 'الإنجليزية',
  'Arabic': 'العربية',
  'Language': 'اللغة',
  'Overview': 'نظرة عامة',
  'Services': 'الخدمات',
  'Packages': 'الباقات',
  'Customers': 'العملاء',
  'Membership Plans': 'خطط العضوية',
  'Subscriptions': 'الاشتراكات',
  'Loyalty': 'الولاء',
  'Administration': 'الإدارة',
  'Appointments': 'المواعيد',
  'Reports': 'التقارير',
  'Next': 'لاحقاً',
  'Workspace': 'مساحة العمل',
  'Current workspace': 'مساحة العمل الحالية',
  'Salon Administration': 'إدارة الصالون',
  'Open navigation': 'فتح التنقل',
  'Close navigation': 'إغلاق التنقل',
  'Close menu': 'إغلاق القائمة',
  'Sign out': 'تسجيل الخروج',
  'Secure owner access': 'وصول آمن للمالك',
  'A calm command centre for every salon decision.': 'مركز قيادة هادئ لكل قرار في الصالون.',
  'Sign in to manage your branch, team, services and operations from one protected workspace.': 'سجّل الدخول لإدارة الفرع والفريق والخدمات والعمليات من مساحة عمل محمية واحدة.',
  'Role-based protection': 'حماية قائمة على الأدوار',
  'Every screen and action follows live backend permissions.': 'تتبع كل شاشة وإجراء صلاحيات الخادم الفعلية.',
  'Branch-aware context': 'سياق واعٍ بالفرع',
  'Your default branch is selected securely at login.': 'يتم اختيار فرعك الافتراضي بأمان عند تسجيل الدخول.',
  'Decision-ready foundation': 'أساس جاهز لاتخاذ القرار',
  'Operational modules will grow inside one consistent dashboard.': 'ستنمو الوحدات التشغيلية داخل لوحة تحكم موحدة.',
  'Welcome back': 'مرحباً بعودتك',
  'Sign in to Kaifac': 'تسجيل الدخول إلى كيفاك',
  'Use the owner email address or phone number created during initial setup.': 'استخدم بريد المالك أو رقم الهاتف الذي تم إنشاؤه أثناء الإعداد الأولي.',
  'Email or phone': 'البريد الإلكتروني أو الهاتف',
  'owner@example.com or phone number': 'owner@example.com أو رقم الهاتف',
  'Password': 'كلمة المرور',
  'Enter your secure password': 'أدخل كلمة المرور الآمنة',
  'Hide password': 'إخفاء كلمة المرور',
  'Show password': 'إظهار كلمة المرور',
  'Protected by signed JWT access': 'محمي بوصول JWT موقّع',
  'Session ends when this browser tab session closes': 'تنتهي الجلسة عند إغلاق جلسة تبويب المتصفح',
  'Sign in securely': 'تسجيل دخول آمن',
  'Cannot sign in?': 'لا يمكنك تسجيل الدخول؟',
  'Confirm that the API is running and use the owner account created during setup.': 'تأكد من تشغيل واجهة API واستخدم حساب المالك الذي تم إنشاؤه أثناء الإعداد.',
  'Preparing secure sign in': 'جارٍ تجهيز تسجيل الدخول الآمن',
  'Unable to check salon status': 'تعذر التحقق من حالة الصالون',
  'Unable to sign in': 'تعذر تسجيل الدخول',
  'Phase 1 control center': 'مركز تحكم المرحلة الأولى',
  'Users, access, branches and settings': 'المستخدمون والوصول والفروع والإعدادات',
  'Manage salon-level security and configuration. Every write is permission checked, branch aware, audited and protected by optimistic concurrency.': 'أدر أمان الصالون وإعداداته. كل تعديل يخضع للتحقق من الصلاحيات وسياق الفرع والتدقيق وحماية التزامن.',
  'Refresh': 'تحديث',
  'Users': 'المستخدمون',
  'Roles & permissions': 'الأدوار والصلاحيات',
  'Branches': 'الفروع',
  'Salon settings': 'إعدادات الصالون',
  'Administration sections': 'أقسام الإدارة',
  'Loading secure administration controls': 'جارٍ تحميل أدوات الإدارة الآمنة',
  'Unable to load administration console': 'تعذر تحميل لوحة الإدارة',
  'Active': 'نشط',
  'Inactive': 'غير نشط',
  'Edit': 'تعديل',
  'View': 'عرض',
  'Activate': 'تفعيل',
  'Deactivate': 'تعطيل',
  'Cancel': 'إلغاء',
  'Close': 'إغلاق',
  'Remove': 'إزالة',
  'Create': 'إنشاء',
  'Save': 'حفظ',
  'Saved': 'تم الحفظ',
  'Optional': 'اختياري',
  'New user': 'مستخدم جديد',
  'New role': 'دور جديد',
  'New branch': 'فرع جديد',
  'User access directory': 'دليل وصول المستخدمين',
  '{count} users': '{count} مستخدمين',
  'Each staff account requires one default branch and at least one scoped role.': 'يتطلب كل حساب موظف فرعاً افتراضياً واحداً ودوراً واحداً على الأقل ضمن نطاق.',
  'Current account': 'الحساب الحالي',
  'No login identity': 'لا توجد هوية تسجيل دخول',
  'Protected account': 'حساب محمي',
  'The current user and OWNER account cannot be edited or deactivated from staff administration.': 'لا يمكن تعديل أو تعطيل المستخدم الحالي أو حساب المالك من إدارة الموظفين.',
  'Duplicate role assignment': 'تعيين دور مكرر',
  'The same role and scope can only be assigned once.': 'لا يمكن تعيين نفس الدور والنطاق إلا مرة واحدة.',
  'User details': 'تفاصيل المستخدم',
  'Create staff user': 'إنشاء مستخدم موظف',
  'User account': 'حساب المستخدم',
  'New secure account': 'حساب آمن جديد',
  'Full name': 'الاسم الكامل',
  'User type': 'نوع المستخدم',
  'Admin': 'مسؤول',
  'Branch manager': 'مدير فرع',
  'Receptionist': 'موظف استقبال',
  'Employee': 'موظف',
  'Email': 'البريد الإلكتروني',
  'Phone': 'الهاتف',
  'Temporary password': 'كلمة مرور مؤقتة',
  'Use at least 10 characters.': 'استخدم 10 أحرف على الأقل.',
  'New password': 'كلمة مرور جديدة',
  'Leave blank to keep the current password.': 'اتركه فارغاً للاحتفاظ بكلمة المرور الحالية.',
  'Branch access': 'وصول الفروع',
  'Role assignments': 'تعيينات الأدوار',
  'Add role': 'إضافة دور',
  'Salon scope': 'نطاق الصالون',
  'Branch scope': 'نطاق الفرع',
  'Select branch': 'اختر الفرع',
  'Add at least one scoped role.': 'أضف دوراً واحداً على الأقل ضمن نطاق.',
  'Save user': 'حفظ المستخدم',
  'Create user': 'إنشاء المستخدم',
  'User profile, branches and role scopes updated.': 'تم تحديث ملف المستخدم والفروع ونطاقات الأدوار.',
  'User created with secure branch and role assignments.': 'تم إنشاء المستخدم بتعيينات فروع وأدوار آمنة.',
  'User deactivated.': 'تم تعطيل المستخدم.',
  'User activated.': 'تم تفعيل المستخدم.',
  'Unable to save user': 'تعذر حفظ المستخدم',
  'Unable to change user status': 'تعذر تغيير حالة المستخدم',
  'Permission engine': 'محرك الصلاحيات',
  '{count} roles': '{count} أدوار',
  'Roles can be assigned at salon level or for an authorized branch.': 'يمكن تعيين الأدوار على مستوى الصالون أو لفرع مصرح به.',
  'Protected owner role': 'دور المالك المحمي',
  '{code} · {count} permissions': '{code} · {count} صلاحيات',
  'No description': 'لا يوجد وصف',
  'Role details': 'تفاصيل الدور',
  'Create role': 'إنشاء دور',
  'Protected OWNER role': 'دور المالك المحمي',
  'New access role': 'دور وصول جديد',
  'Protected system role': 'دور نظام محمي',
  'The OWNER role is synchronized with the permission catalog and cannot be edited or deactivated here.': 'يتزامن دور المالك مع دليل الصلاحيات ولا يمكن تعديله أو تعطيله هنا.',
  'Role code': 'رمز الدور',
  'Role name': 'اسم الدور',
  'Description': 'الوصف',
  'Save role': 'حفظ الدور',
  'Role and permission assignments updated.': 'تم تحديث الدور وتعيينات الصلاحيات.',
  'Role created.': 'تم إنشاء الدور.',
  'Role deactivated.': 'تم تعطيل الدور.',
  'Role activated.': 'تم تفعيل الدور.',
  'Unable to save role': 'تعذر حفظ الدور',
  'Unable to change role status': 'تعذر تغيير حالة الدور',
  'Branch directory': 'دليل الفروع',
  '{count} branches': '{count} فروع',
  '{count} active branches are available for user assignment.': 'يتوفر {count} فروع نشطة لتعيين المستخدمين.',
  'Address not configured': 'العنوان غير مهيأ',
  'Edit branch': 'تعديل الفرع',
  'Create branch': 'إنشاء فرع',
  'Branch details': 'تفاصيل الفرع',
  'New salon branch': 'فرع صالون جديد',
  'Branch code': 'رمز الفرع',
  'Branch name': 'اسم الفرع',
  'Timezone': 'المنطقة الزمنية',
  'Postal code': 'الرمز البريدي',
  'Address line 1': 'سطر العنوان الأول',
  'Address line 2': 'سطر العنوان الثاني',
  'Locality': 'المنطقة',
  'Administrative area': 'المحافظة / المنطقة الإدارية',
  'Save changes': 'حفظ التغييرات',
  'Branch details updated.': 'تم تحديث تفاصيل الفرع.',
  'Branch created and your owner access was added.': 'تم إنشاء الفرع وإضافة وصول المالك.',
  'Branch deactivated.': 'تم تعطيل الفرع.',
  'Branch activated.': 'تم تفعيل الفرع.',
  'Unable to save branch': 'تعذر حفظ الفرع',
  'Unable to change branch status': 'تعذر تغيير حالة الفرع',
  'Salon configuration': 'إعدادات الصالون',
  'Currency, timezone and tax': 'العملة والمنطقة الزمنية والضريبة',
  'These values are trusted backend settings and are never calculated independently by client applications.': 'هذه قيم موثوقة من الخادم ولا تحسبها تطبيقات العميل بشكل مستقل.',
  'Currency code': 'رمز العملة',
  'Currency symbol': 'رمز العملة المرئي',
  'Currency decimal digits': 'المنازل العشرية للعملة',
  'Salon timezone': 'المنطقة الزمنية للصالون',
  'Date format': 'تنسيق التاريخ',
  'Time format': 'تنسيق الوقت',
  'Week start day': 'يوم بداية الأسبوع',
  'Fiscal start month': 'شهر بداية السنة المالية',
  'Fiscal start day': 'يوم بداية السنة المالية',
  'Invoice rounding mode': 'طريقة تقريب الفاتورة',
  'Rounding decimal digits': 'المنازل العشرية للتقريب',
  'Half up': 'تقريب النصف للأعلى',
  'Half even': 'تقريب النصف للزوجي',
  'Down': 'للأسفل',
  'Up': 'للأعلى',
  'Tax enabled': 'الضريبة مفعلة',
  'Tax rates remain effective-dated backend records.': 'تظل معدلات الضريبة سجلات مؤرخة على الخادم.',
  'Prices include tax': 'الأسعار تشمل الضريبة',
  'Controls how invoice totals are interpreted later in POS.': 'يحدد كيفية تفسير إجماليات الفواتير لاحقاً في نقطة البيع.',
  'Save salon settings': 'حفظ إعدادات الصالون',
  'Currency, timezone, invoice and tax settings updated.': 'تم تحديث العملة والمنطقة الزمنية والفاتورة والضريبة.',
  'Localization': 'اللغات',
  'Enabled salon languages': 'لغات الصالون المفعلة',
  'Required languages cannot be disabled. One enabled language must remain the default.': 'لا يمكن تعطيل اللغات المطلوبة ويجب إبقاء لغة مفعلة واحدة كلغة افتراضية.',
  'Required': 'مطلوبة',
  'Make {name} default': 'اجعل {name} اللغة الافتراضية',
  'Save languages': 'حفظ اللغات',
  'Default language required': 'اللغة الافتراضية مطلوبة',
  'Select one enabled default language.': 'اختر لغة افتراضية مفعلة واحدة.',
  'Salon languages updated.': 'تم تحديث لغات الصالون.',
  'Payment foundation': 'أساس المدفوعات',
  'Payment methods': 'طرق الدفع',
  'Provider secrets are referenced by name only. Live KNET/card integrations still require approved provider credentials.': 'تتم الإشارة إلى أسرار المزود بالاسم فقط، وتتطلب تكاملات KNET والبطاقات بيانات اعتماد معتمدة.',
  'Provider code': 'رمز المزود',
  'Secret reference': 'مرجع السر',
  'Save payment methods': 'حفظ طرق الدفع',
  'Payment method display and provider settings updated.': 'تم تحديث عرض طرق الدفع وإعدادات المزود.',
  'Unable to update salon settings': 'تعذر تحديث إعدادات الصالون',
  'Advanced foundation': 'الأساس المتقدم',
  'Branch overrides, tax and notification templates': 'تجاوزات الفروع والضرائب وقوالب الإشعارات',
  'These records prepare later operational modules without enabling unfinished transactions.': 'تجهز هذه السجلات الوحدات التشغيلية اللاحقة دون تفعيل معاملات غير مكتملة.',
  'Refresh foundation': 'تحديث الأساس',
  'Branch overrides': 'تجاوزات الفروع',
  'Tax structure': 'هيكل الضريبة',
  'Notification templates': 'قوالب الإشعارات',
  'Loading foundation settings…': 'جارٍ تحميل إعدادات الأساس…',
  'Unable to load foundation settings': 'تعذر تحميل إعدادات الأساس',
  'Branch': 'الفرع',
  'Reset to salon defaults': 'إعادة ضبط إعدادات الصالون الافتراضية',
  'Inheritance': 'التوريث',
  'Save branch overrides': 'حفظ تجاوزات الفرع',
  'Branch overrides saved. Empty fields continue to inherit salon settings.': 'تم حفظ تجاوزات الفرع، وتستمر الحقول الفارغة في توريث إعدادات الصالون.',
  'Unable to save branch overrides': 'تعذر حفظ تجاوزات الفرع',
  'Create a branch before configuring branch overrides.': 'أنشئ فرعاً قبل إعداد تجاوزات الفرع.',
  'Inherit': 'توريث',
  'Enabled': 'مفعل',
  'Disabled': 'معطل',
  'Yes': 'نعم',
  'No': 'لا',
  'Tax foundation only': 'أساس الضريبة فقط',
  'Tax schemes and rates are configured here. POS will later resolve and commit tax totals on the backend inside the atomic sale transaction.': 'يتم إعداد مخططات ومعدلات الضريبة هنا، وستحسب نقطة البيع الإجماليات على الخادم داخل معاملة بيع ذرية.',
  'Configured tax': 'الضريبة المهيأة',
  'Schemes, components and rates': 'المخططات والمكونات والمعدلات',
  'Tax inclusive': 'شامل الضريبة',
  'Tax exclusive': 'غير شامل الضريبة',
  'No effective rates yet.': 'لا توجد معدلات سارية بعد.',
  'No components yet.': 'لا توجد مكونات بعد.',
  'No tax schemes configured.': 'لا توجد مخططات ضريبية مهيأة.',
  'Tax scheme': 'مخطط الضريبة',
  'Edit scheme': 'تعديل المخطط',
  'Create scheme': 'إنشاء مخطط',
  'Code': 'الرمز',
  'Name': 'الاسم',
  'Scheme-level tax interpretation.': 'تفسير الضريبة على مستوى المخطط.',
  'Save scheme': 'حفظ المخطط',
  'Tax component': 'مكون الضريبة',
  'Edit component': 'تعديل المكون',
  'Create component': 'إنشاء مكون',
  'Scheme': 'المخطط',
  'Select active scheme': 'اختر مخططاً نشطاً',
  'Calculation order': 'ترتيب الحساب',
  'Save component': 'حفظ المكون',
  'Effective tax rate': 'معدل الضريبة الساري',
  'Edit rate': 'تعديل المعدل',
  'Create rate': 'إنشاء معدل',
  'Component': 'المكون',
  'Select active component': 'اختر مكوناً نشطاً',
  'Scope': 'النطاق',
  'Salon': 'الصالون',
  'Percentage': 'النسبة المئوية',
  'Effective from': 'ساري من',
  'Effective to': 'ساري حتى',
  'Rate enabled': 'المعدل مفعل',
  'Disabled rates remain preserved for audit history.': 'تبقى المعدلات المعطلة محفوظة لسجل التدقيق.',
  'Save rate': 'حفظ المعدل',
  'Tax scheme updated.': 'تم تحديث مخطط الضريبة.',
  'Tax scheme created.': 'تم إنشاء مخطط الضريبة.',
  'Tax component updated.': 'تم تحديث مكون الضريبة.',
  'Tax component created.': 'تم إنشاء مكون الضريبة.',
  'Tax rate updated.': 'تم تحديث معدل الضريبة.',
  'Effective-dated tax rate created.': 'تم إنشاء معدل ضريبة مؤرخ السريان.',
  'Unable to update tax settings': 'تعذر تحديث إعدادات الضريبة',
  'Provider boundary': 'حدود المزود',
  'Templates and language/scope rules are configured here. Live WhatsApp, SMS and push delivery still requires provider credentials and approvals.': 'يتم إعداد القوالب وقواعد اللغة والنطاق هنا، ويتطلب الإرسال الفعلي عبر واتساب والرسائل والإشعارات بيانات اعتماد وموافقات المزود.',
  'Template directory': 'دليل القوالب',
  '{count} templates': '{count} قوالب',
  'New template': 'قالب جديد',
  'Message template': 'قالب الرسالة',
  'Edit template': 'تعديل القالب',
  'Create template': 'إنشاء قالب',
  'Template code': 'رمز القالب',
  'Channel': 'القناة',
  'WhatsApp': 'واتساب',
  'SMS': 'رسالة نصية',
  'Push notification': 'إشعار فوري',
  'Select enabled language': 'اختر لغة مفعلة',
  'Subject': 'الموضوع',
  'Useful for push notifications; SMS and WhatsApp may leave it empty.': 'مفيد للإشعارات الفورية ويمكن تركه فارغاً للرسائل وواتساب.',
  'Message body': 'نص الرسالة',
  'Use stable placeholders agreed with the future notification dispatcher.': 'استخدم عناصر نائبة ثابتة متفقاً عليها مع موزع الإشعارات المستقبلي.',
  'Save template': 'حفظ القالب',
  'Create template': 'إنشاء القالب',
  'No notification templates configured.': 'لا توجد قوالب إشعارات مهيأة.',
  'Notification template updated.': 'تم تحديث قالب الإشعار.',
  'Notification template created.': 'تم إنشاء قالب الإشعار.',
  'Template deactivated.': 'تم تعطيل القالب.',
  'Template activated.': 'تم تفعيل القالب.',
  'Unable to update notification template': 'تعذر تحديث قالب الإشعار',
};

const LocaleContext = createContext<LocaleContextValue | null>(null);

function initialLocale(): AdminLocale {
  const stored = localStorage.getItem(storageKey);
  if (stored === 'en' || stored === 'ar') return stored;
  return navigator.language.toLowerCase().startsWith('ar') ? 'ar' : 'en';
}

function interpolate(source: string, values?: TranslationValues): string {
  if (!values) return source;
  return source.replace(/\{(\w+)\}/g, (match, key: string) =>
    Object.prototype.hasOwnProperty.call(values, key) ? String(values[key]) : match,
  );
}

export function LocaleProvider({ children }: { children: ReactNode }) {
  const [locale, setLocaleState] = useState<AdminLocale>(initialLocale);
  const direction = locale === 'ar' ? 'rtl' : 'ltr';

  useEffect(() => {
    localStorage.setItem(storageKey, locale);
    document.documentElement.lang = locale;
    document.documentElement.dir = direction;
  }, [direction, locale]);

  const setLocale = useCallback((next: AdminLocale) => setLocaleState(next), []);
  const t = useCallback(
    (source: string, values?: TranslationValues) =>
      interpolate(locale === 'ar' ? arabic[source] ?? source : source, values),
    [locale],
  );
  const value = useMemo<LocaleContextValue>(
    () => ({ locale, direction, setLocale, t }),
    [direction, locale, setLocale, t],
  );

  return <LocaleContext.Provider value={value}>{children}</LocaleContext.Provider>;
}

export function useLocale(): LocaleContextValue {
  const value = useContext(LocaleContext);
  if (!value) throw new Error('useLocale must be used inside LocaleProvider.');
  return value;
}

export function LanguageSelect({ compact = false }: { compact?: boolean }) {
  const { locale, setLocale, t } = useLocale();
  return (
    <label className={`language-select ${compact ? 'language-select--compact' : ''}`}>
      {!compact && <span>{t('Language')}</span>}
      <select
        aria-label={t('Language')}
        value={locale}
        onChange={(event) => setLocale(event.target.value === 'ar' ? 'ar' : 'en')}
      >
        <option value="en">{t('English')}</option>
        <option value="ar">{t('Arabic')}</option>
      </select>
    </label>
  );
}

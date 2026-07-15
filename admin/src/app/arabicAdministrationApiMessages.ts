const exactTranslations = new Map<string, string>([
  ['Currency decimal digits must be between 0 and 4.', 'يجب أن تكون المنازل العشرية للعملة بين 0 و4.'],
  ['Rounding decimal digits must be between 0 and 4.', 'يجب أن تكون المنازل العشرية للتقريب بين 0 و4.'],
  ['Week start day must be between 0 and 6.', 'يجب أن يكون يوم بداية الأسبوع بين 0 و6.'],
  ['Fiscal year month must be between 1 and 12.', 'يجب أن يكون شهر بداية السنة المالية بين 1 و12.'],
  ['Fiscal year day must be between 1 and 31.', 'يجب أن يكون يوم بداية السنة المالية بين 1 و31.'],
  ['Prices cannot include tax when tax is disabled.', 'لا يمكن أن تشمل الأسعار الضريبة عندما تكون الضريبة معطلة.'],
  ['Enable at least one language.', 'فعّل لغة واحدة على الأقل.'],
  ['Enabled languages cannot contain duplicates.', 'لا يمكن أن تحتوي اللغات المفعلة على قيم مكررة.'],
  ['The default language must be enabled.', 'يجب تفعيل اللغة الافتراضية.'],
  ['At least one payment method is required.', 'مطلوب طريقة دفع واحدة على الأقل.'],
  ['Payment methods cannot contain null entries.', 'لا يمكن أن تحتوي طرق الدفع على إدخالات فارغة.'],
  ['Payment methods cannot contain duplicates.', 'لا يمكن أن تحتوي طرق الدفع على قيم مكررة.'],
  ['A valid payment method is required.', 'طريقة دفع صالحة مطلوبة.'],
  ['Payment display order must be between 0 and 9999.', 'يجب أن يكون ترتيب عرض طريقة الدفع بين 0 و9999.'],
  ['A valid payment method version is required.', 'إصدار صالح لطريقة الدفع مطلوب.'],
  ['Select at least one permission.', 'اختر صلاحية واحدة على الأقل.'],
  ['Permissions must be unique valid identifiers.', 'يجب أن تكون الصلاحيات معرفات صالحة وفريدة.'],
  ['Provide an email address or phone number.', 'أدخل بريداً إلكترونياً أو رقم هاتف.'],
  ['User type must be ADMIN, BRANCH_MANAGER, RECEPTIONIST or EMPLOYEE.', 'يجب أن يكون نوع المستخدم ADMIN أو BRANCH_MANAGER أو RECEPTIONIST أو EMPLOYEE.'],
  ['Password must contain between 10 and 200 characters.', 'يجب أن تحتوي كلمة المرور على ما بين 10 و200 حرف.'],
  ['Assign at least one branch.', 'عيّن فرعاً واحداً على الأقل.'],
  ['Branch assignments cannot contain null entries.', 'لا يمكن أن تحتوي تعيينات الفروع على إدخالات فارغة.'],
  ['Branch assignments must be unique valid identifiers.', 'يجب أن تكون تعيينات الفروع معرفات صالحة وفريدة.'],
  ['Exactly one active default branch is required.', 'مطلوب فرع افتراضي نشط واحد بالضبط.'],
  ['Assign at least one role.', 'عيّن دوراً واحداً على الأقل.'],
  ['Role assignments cannot contain null entries.', 'لا يمكن أن تحتوي تعيينات الأدوار على إدخالات فارغة.'],
  ['Role scope must be SALON or BRANCH.', 'يجب أن يكون نطاق الدور SALON أو BRANCH.'],
  ['Role assignments must be unique valid identifiers.', 'يجب أن تكون تعيينات الأدوار معرفات صالحة وفريدة.'],
  ['SALON roles cannot have a branch and BRANCH roles require one.', 'لا يمكن أن يكون لدور SALON فرع، بينما يتطلب دور BRANCH فرعاً.'],
  ['Enter a valid phone number.', 'أدخل رقم هاتف صالحاً.'],
  ['Enter a valid email address.', 'أدخل بريداً إلكترونياً صالحاً.'],
  ['A valid branch is required.', 'فرع صالح مطلوب.'],
  ['Calculation order must be between 0 and 100.', 'يجب أن يكون ترتيب الحساب بين 0 و100.'],
  ['Select an enabled language.', 'اختر لغة مفعلة.'],
  ['Channel must be WHATSAPP, SMS or PUSH.', 'يجب أن تكون القناة WHATSAPP أو SMS أو PUSH.'],
  ['Salon-scoped settings cannot have a branch.', 'لا يمكن أن تحتوي إعدادات نطاق الصالون على فرع.'],
  ['Branch-scoped settings require a branch.', 'تتطلب إعدادات نطاق الفرع تحديد فرع.'],
  ['Scope must be SALON or BRANCH.', 'يجب أن يكون النطاق SALON أو BRANCH.'],
]);

const displayLabels = new Map<string, string>([
  ['Currency code', 'رمز العملة'],
  ['Currency symbol', 'رمز عرض العملة'],
  ['Timezone', 'المنطقة الزمنية'],
  ['Default language', 'اللغة الافتراضية'],
  ['Date format', 'تنسيق التاريخ'],
  ['Time format', 'تنسيق الوقت'],
  ['Invoice rounding mode', 'وضع تقريب الفاتورة'],
  ['Payment display name', 'اسم عرض طريقة الدفع'],
  ['Provider code', 'رمز مزود الخدمة'],
  ['Secret reference', 'مرجع السر'],
  ['Branch code', 'رمز الفرع'],
  ['Branch name', 'اسم الفرع'],
  ['Phone', 'رقم الهاتف'],
  ['Address line 1', 'سطر العنوان الأول'],
  ['Address line 2', 'سطر العنوان الثاني'],
  ['Locality', 'المنطقة'],
  ['Administrative area', 'المنطقة الإدارية'],
  ['Postal code', 'الرمز البريدي'],
  ['Role code', 'رمز الدور'],
  ['Role name', 'اسم الدور'],
  ['Description', 'الوصف'],
  ['Full name', 'الاسم الكامل'],
  ['Rounding mode', 'وضع التقريب'],
  ['Tax scheme code', 'رمز مخطط الضريبة'],
  ['Tax scheme name', 'اسم مخطط الضريبة'],
  ['Tax component code', 'رمز مكون الضريبة'],
  ['Tax component name', 'اسم مكون الضريبة'],
  ['Template code', 'رمز القالب'],
  ['Subject', 'الموضوع'],
  ['Template body', 'محتوى القالب'],
]);

function translateDisplayLabel(source: string): string {
  return displayLabels.get(source) ?? source;
}

export function translateArabicAdministrationApiMessage(source: string): string | undefined {
  const exact = exactTranslations.get(source);
  if (exact) return exact;

  const requiredMatch = /^(.+) is required\.$/.exec(source);
  if (requiredMatch?.[1]) {
    return `${translateDisplayLabel(requiredMatch[1])} مطلوب.`;
  }

  const maxLengthMatch = /^(.+) cannot exceed (\d+) characters\.$/.exec(source);
  if (maxLengthMatch?.[1] && maxLengthMatch[2]) {
    return `لا يمكن أن يتجاوز ${translateDisplayLabel(maxLengthMatch[1])} ${maxLengthMatch[2]} حرفاً.`;
  }

  const codeCharactersMatch = /^(.+) can contain letters, digits, hyphens and underscores only\.$/.exec(source);
  if (codeCharactersMatch?.[1]) {
    return `يمكن أن يحتوي ${translateDisplayLabel(codeCharactersMatch[1])} على أحرف وأرقام وشرطات وشرطات سفلية فقط.`;
  }

  const fiscalDayMatch = /^Fiscal start day cannot exceed (\d+) for the selected month\.$/.exec(source);
  if (fiscalDayMatch?.[1]) {
    return `لا يمكن أن يتجاوز يوم بدء السنة المالية ${fiscalDayMatch[1]} للشهر المحدد.`;
  }

  const unavailableLanguagesMatch = /^Required language catalog entries are unavailable: (.+)\.$/.exec(source);
  if (unavailableLanguagesMatch?.[1]) {
    return `إدخالات اللغات المطلوبة غير متاحة في الدليل: ${unavailableLanguagesMatch[1]}.`;
  }

  const requiredLanguagesMatch = /^Required salon languages cannot be disabled: (.+)\.$/.exec(source);
  if (requiredLanguagesMatch?.[1]) {
    return `لا يمكن تعطيل لغات الصالون المطلوبة: ${requiredLanguagesMatch[1]}.`;
  }

  const templateLanguagesMatch = /^Deactivate active notification templates before disabling these languages: (.+)\.$/.exec(source);
  if (templateLanguagesMatch?.[1]) {
    return `عطّل قوالب الإشعارات النشطة قبل تعطيل هذه اللغات: ${templateLanguagesMatch[1]}.`;
  }

  const missingConsolePermissionsMatch = /^This role update would remove your own Administration Console access\. Missing permissions: (.+)\.$/.exec(source);
  if (missingConsolePermissionsMatch?.[1]) {
    return `سيؤدي تحديث الدور هذا إلى إزالة وصولك إلى وحدة الإدارة. الصلاحيات المفقودة: ${missingConsolePermissionsMatch[1]}.`;
  }

  const permissionsMatch = /^Salon-level permissions are required: (.+)\.$/.exec(source);
  if (permissionsMatch?.[1]) {
    return `صلاحيات على مستوى الصالون مطلوبة: ${permissionsMatch[1]}.`;
  }

  const permissionMatch = /^Salon-level permission '(.+)' is required\.$/.exec(source);
  if (permissionMatch?.[1]) {
    return `الصلاحية '${permissionMatch[1]}' مطلوبة على مستوى الصالون.`;
  }

  const phoneLengthMatch = /^Phone number must contain between (\d+) and (\d+) digits after the country code\.$/.exec(source);
  if (phoneLengthMatch?.[1] && phoneLengthMatch[2]) {
    return `يجب أن يحتوي رقم الهاتف على ما بين ${phoneLengthMatch[1]} و${phoneLengthMatch[2]} أرقام بعد رمز الدولة.`;
  }

  const requestFailedMatch = /^Request failed \((\d+)\)$/.exec(source);
  if (requestFailedMatch?.[1]) {
    return `فشل الطلب (${requestFailedMatch[1]})`;
  }

  return undefined;
}

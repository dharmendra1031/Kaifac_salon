export interface PhoneRules {
  phoneCountryCode: string;
  phoneMinLength: number | null;
  phoneMaxLength: number | null;
}

//export function normalizePhoneInput(value: string, rules: PhoneRules): string {
//  let digits = value.replace(/\D/g, '');
//  const prefix = rules.phoneCountryCode.replace(/\D/g, '');
//  const maximum = rules.phoneMaxLength ?? 30;
//  if (prefix && digits.startsWith(prefix) && digits.length > maximum) {
//    digits = digits.slice(prefix.length);
//  }
//  return digits.slice(0, maximum);
//}

export function normalizePhoneInput( value: string | null | undefined,rules: PhoneRules): string {
  let digits = (value ?? '').replace(/\D/g, '');

  const prefix = (rules.phoneCountryCode ?? '').replace(/\D/g, '');
  const maximum = rules.phoneMaxLength ?? 8;

  if (prefix && digits.startsWith(prefix) && digits.length > maximum) {
    digits = digits.slice(prefix.length);
  }

  return digits.slice(0, maximum);
}


export function phoneLengthError(value: string, rules: PhoneRules): string | null {
  if (!value) return null;
  const minimum = rules.phoneMinLength ?? 1;
  const maximum = rules.phoneMaxLength ?? 30;
  if (value.length >= minimum && value.length <= maximum) return null;
  return minimum === maximum
    ? `Enter ${minimum} local digits.`
    : `Enter ${minimum}-${maximum} local digits.`;
}

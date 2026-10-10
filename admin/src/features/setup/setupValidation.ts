import { setupCountryRules, setupFieldSteps, setupLanguageOptions } from './setupConfig';
import type { SetupFormState, SetupStep, ValidationErrors } from './setupTypes';

export function normalizeLocalPhone(
  value: string,
  countryCode: SetupFormState['countryCode'],
): string {
  const rules = setupCountryRules[countryCode];
  let digits = value.replace(/\D/g, '');
  const prefix = rules.phoneCountryCode.replace(/\D/g, '');
  if (digits.startsWith(prefix) && digits.length > rules.phoneDigits) {
    digits = digits.slice(prefix.length);
  }
  return digits.slice(0, rules.phoneDigits);
}

export function validateSetupStep(step: SetupStep, form: SetupFormState): ValidationErrors {
  const errors: ValidationErrors = {};

  if (step === 0) {
    validateRequiredCode(errors, 'SalonCode', form.salonCode, 50);
    validateRequiredText(errors, 'SalonName', form.salonName, 160, 'Salon name');
    validatePhone(errors, 'BusinessPhone', form.businessPhone, form.countryCode);
    validateEmail(errors, 'BusinessEmail', form.businessEmail, 'business');

    const allowedLanguages = new Set(
      setupLanguageOptions[form.countryCode].map((item) => item.code),
    );
    const defaultLanguageCode = setupCountryRules[form.countryCode].defaultLanguageCode;
    if (form.enabledLanguageCodes.length === 0) {
      errors.EnabledLanguageCodes = 'Select at least one language.';
    } else if (form.enabledLanguageCodes.some((code) => !allowedLanguages.has(code))) {
      errors.EnabledLanguageCodes = 'Select only languages supported by the chosen country.';
    } else if (!form.enabledLanguageCodes.includes(defaultLanguageCode)) {
      errors.EnabledLanguageCodes = 'The country default language must remain enabled.';
    }
  }

  if (step === 1) {
    validateRequiredCode(errors, 'BranchCode', form.branchCode, 50);
    validateRequiredText(errors, 'BranchName', form.branchName, 160, 'Branch name');
    validatePhone(errors, 'BranchPhone', form.branchPhone, form.countryCode);
    validateEmail(errors, 'BranchEmail', form.branchEmail, 'branch');
    validateOptionalLength(errors, 'AddressLine1', form.addressLine1, 250, 'Address line 1');
    validateOptionalLength(errors, 'AddressLine2', form.addressLine2, 250, 'Address line 2');
    validateOptionalLength(errors, 'Locality', form.locality, 120, 'City / locality');
    validateOptionalLength(
      errors,
      'AdministrativeArea',
      form.administrativeArea,
      120,
      'State / governorate',
    );
    validateOptionalLength(errors, 'PostalCode', form.postalCode, 20, 'Postal code');
  }

  if (step === 2) {
    validateRequiredText(errors, 'OwnerName', form.ownerName, 160, 'Owner name');
    const ownerEmail = form.ownerEmail.trim();
    const ownerPhone = form.ownerPhone.trim();
    if (!ownerEmail && !ownerPhone) {
      errors.OwnerEmail = 'Owner email or phone is required for login.';
    }
    validateEmail(errors, 'OwnerEmail', form.ownerEmail, 'owner');
    validatePhone(errors, 'OwnerPhone', form.ownerPhone, form.countryCode);

    if (!form.password) {
      errors.Password = 'Owner password is required.';
    } else if (form.password.length > 128) {
      errors.Password = 'Owner password cannot exceed 128 characters.';
    } else if (!isStrongPassword(form.password)) {
      errors.Password =
        'Use 10+ characters with uppercase, lowercase, number and special character.';
    }

    if (!form.setupKey.trim()) errors.SetupKey = 'Deployment setup key is required.';
  }

  return errors;
}

export function resolveValidationStep(errors: ValidationErrors): SetupStep {
  const firstField = Object.keys(errors)[0]?.toLowerCase();
  return firstField ? (setupFieldSteps[firstField] ?? 0) : 0;
}

export function resolveServerErrorStep(errors: Record<string, string[]>): SetupStep | null {
  const firstField = Object.keys(errors)[0]?.toLowerCase();
  return firstField ? (setupFieldSteps[firstField] ?? null) : null;
}

export function focusFirstInvalidField(errors: ValidationErrors) {
  const firstField = Object.keys(errors)[0];
  if (!firstField) return;

  window.setTimeout(() => {
    const clientFieldId =
      firstField.toLowerCase() === 'enabledlanguagecodes'
        ? 'languages'
        : toClientFieldName(firstField);
    const element = document.getElementById(clientFieldId);
    const focusTarget = element?.matches('input, select, textarea, button, [tabindex]')
      ? element
      : element?.querySelector<HTMLElement>('input, select, textarea, button, [tabindex]');
    focusTarget?.focus();
  }, 0);
}

export function toServerFieldName(field: keyof SetupFormState): string {
  return field.charAt(0).toUpperCase() + field.slice(1);
}

export function emptyToNull(value: string): string | null {
  const trimmedValue = value.trim();
  return trimmedValue.length > 0 ? trimmedValue : null;
}

function validateRequiredCode(
  errors: ValidationErrors,
  field: string,
  value: string,
  maxLength: number,
) {
  const normalized = value.trim();
  if (!normalized) {
    errors[field] = `${field.replace(/([a-z])([A-Z])/g, '$1 $2')} is required.`;
  } else if (normalized.length > maxLength) {
    errors[field] =
      `${field.replace(/([a-z])([A-Z])/g, '$1 $2')} cannot exceed ${maxLength} characters.`;
  } else if (!isValidBusinessCode(normalized)) {
    errors[field] = 'Use letters, numbers, hyphens or underscores only.';
  }
}

function validateRequiredText(
  errors: ValidationErrors,
  field: string,
  value: string,
  maxLength: number,
  label: string,
) {
  const normalized = value.trim();
  if (!normalized) errors[field] = `${label} is required.`;
  else if (normalized.length > maxLength)
    errors[field] = `${label} cannot exceed ${maxLength} characters.`;
}

function validateOptionalLength(
  errors: ValidationErrors,
  field: string,
  value: string,
  maxLength: number,
  label: string,
) {
  if (value.trim().length > maxLength)
    errors[field] = `${label} cannot exceed ${maxLength} characters.`;
}

function validateEmail(errors: ValidationErrors, field: string, value: string, label: string) {
  const normalized = value.trim();
  if (!normalized) return;
  if (normalized.length > 254 || !isValidEmail(normalized)) {
    errors[field] = `Enter a valid ${label} email.`;
  }
}

function validatePhone(
  errors: ValidationErrors,
  field: string,
  value: string,
  countryCode: SetupFormState['countryCode'],
) {
  const normalized = value.trim();
  if (!normalized) return;
  if (normalized.length > 30 || !/^\+?[0-9\s().\-/]+$/.test(normalized)) {
    errors[field] = 'Enter a valid phone number.';
    return;
  }

  const rules = setupCountryRules[countryCode];
  const countryDigits = rules.phoneCountryCode.replace(/\D/g, '');
  let digits = normalized.replace(/\D/g, '');
  if (
    digits.startsWith(countryDigits) &&
    digits.length === countryDigits.length + rules.phoneDigits
  ) {
    digits = digits.slice(countryDigits.length);
  }
  if (digits.length !== rules.phoneDigits) {
    errors[field] = `Enter ${rules.phoneDigits} local digits for the selected country.`;
  }
}

function toClientFieldName(field: string): string {
  return field.charAt(0).toLowerCase() + field.slice(1);
}

function isValidEmail(value: string): boolean {
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.trim());
}

function isValidBusinessCode(value: string): boolean {
  return /^[A-Za-z0-9][A-Za-z0-9_-]*$/.test(value.trim());
}

function isStrongPassword(value: string): boolean {
  return (
    value.length >= 10 &&
    /[A-Z]/.test(value) &&
    /[a-z]/.test(value) &&
    /\d/.test(value) &&
    /[^A-Za-z0-9]/.test(value)
  );
}

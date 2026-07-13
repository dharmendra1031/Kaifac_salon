import { setupFieldSteps } from './setupConfig';
import type { SetupFormState, SetupStep, ValidationErrors } from './setupTypes';

export function validateSetupStep(
  step: SetupStep,
  form: SetupFormState,
): ValidationErrors {
  const errors: ValidationErrors = {};

  if (step === 0) {
    if (!form.salonCode.trim()) {
      errors.SalonCode = 'Salon code is required.';
    } else if (!isValidBusinessCode(form.salonCode)) {
      errors.SalonCode = 'Use letters, numbers, hyphens or underscores only.';
    }

    if (!form.salonName.trim()) errors.SalonName = 'Salon name is required.';
    if (form.businessEmail && !isValidEmail(form.businessEmail)) {
      errors.BusinessEmail = 'Enter a valid business email.';
    }
    if (form.enabledLanguageCodes.length === 0) {
      errors.EnabledLanguageCodes = 'Select at least one language.';
    }
  }

  if (step === 1) {
    if (!form.branchCode.trim()) {
      errors.BranchCode = 'Branch code is required.';
    } else if (!isValidBusinessCode(form.branchCode)) {
      errors.BranchCode = 'Use letters, numbers, hyphens or underscores only.';
    }

    if (!form.branchName.trim()) errors.BranchName = 'Branch name is required.';
    if (form.branchEmail && !isValidEmail(form.branchEmail)) {
      errors.BranchEmail = 'Enter a valid branch email.';
    }
  }

  if (step === 2) {
    if (!form.ownerName.trim()) errors.OwnerName = 'Owner name is required.';
    if (!form.ownerEmail.trim() && !form.ownerPhone.trim()) {
      errors.OwnerEmail = 'Owner email or phone is required for login.';
    }
    if (form.ownerEmail && !isValidEmail(form.ownerEmail)) {
      errors.OwnerEmail = 'Enter a valid owner email.';
    }
    if (!form.password) {
      errors.Password = 'Owner password is required.';
    } else if (!isStrongPassword(form.password)) {
      errors.Password = 'Use 10+ characters with uppercase, lowercase, number and special character.';
    }
    if (!form.setupKey.trim()) errors.SetupKey = 'Deployment setup key is required.';
  }

  return errors;
}

export function resolveValidationStep(errors: ValidationErrors): SetupStep {
  const firstField = Object.keys(errors)[0]?.toLowerCase();
  return firstField ? setupFieldSteps[firstField] ?? 0 : 0;
}

export function resolveServerErrorStep(
  errors: Record<string, string[]>,
): SetupStep | null {
  const firstField = Object.keys(errors)[0]?.toLowerCase();
  return firstField ? setupFieldSteps[firstField] ?? null : null;
}

export function focusFirstInvalidField(errors: ValidationErrors) {
  const firstField = Object.keys(errors)[0];
  if (!firstField) return;

  window.setTimeout(() => {
    document.getElementById(toClientFieldName(firstField))?.focus();
  }, 0);
}

export function toServerFieldName(field: keyof SetupFormState): string {
  return field.charAt(0).toUpperCase() + field.slice(1);
}

export function emptyToNull(value: string): string | null {
  const trimmedValue = value.trim();
  return trimmedValue.length > 0 ? trimmedValue : null;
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
  return value.length >= 10
    && /[A-Z]/.test(value)
    && /[a-z]/.test(value)
    && /\d/.test(value)
    && /[^A-Za-z0-9]/.test(value);
}

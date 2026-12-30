import { DateInput } from '../../../../shared/DateInput';
import { useEffect, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import {
  Field,
  Icon,
  InlineAlert,
  TextInput,
  ActionButton,
  SelectInput,
  TextAreaInput,
} from '../../shared/ui';
import { ImageUploadField } from '../../shared/ImageUploadField';
import { normalizePhoneInput, phoneLengthError } from '../../shared/phone';
import { createCustomer, updateCustomer } from './customersApi';
import {
  customerToDraft,
  emptyCustomerDraft,
  type Customer,
  type CustomerDraft,
  type CustomerOptions,
} from './customerTypes';

interface CustomerFormProps {
  token: string;
  customer: Customer | null;
  options: CustomerOptions;
  onClose: () => void;
  onSaved: (customer: Customer) => void;
}

export function CustomerForm({ token, customer, options, onClose, onSaved }: CustomerFormProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<CustomerDraft>(() =>
    customer ? customerToDraft(customer) : emptyCustomerDraft,
  );
  const [error, setError] = useState<ApiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = Boolean(customer);
  const today = options.todayLocalDate || localDateInputValue(new Date());
  const mobileError = phoneLengthError(draft.mobile, options);
  const whatsAppError = phoneLengthError(draft.whatsApp, options);

  useEffect(() => {
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    return () => {
      document.body.style.overflow = previousOverflow;
    };
  }, []);

  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape' && !submitLock.current) {
        onClose();
      }
    }

    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [onClose]);

  function requestClose() {
    if (!submitLock.current) {
      onClose();
    }
  }

  function updateDraft(field: keyof CustomerDraft, value: string) {
    setDraft((current) => ({ ...current, [field]: value }));
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current) return;
    if (mobileError || whatsAppError) return;

    submitLock.current = true;
    setError(null);
    setIsSubmitting(true);

    try {
      const nullable = (value: string) => value.trim() || null;
      const payload = {
        fullName: draft.fullName.trim(),
        photoUrl: draft.photoUrl.trim() || null,
        mobile: draft.mobile.trim(),
        whatsApp: nullable(draft.whatsApp),
        email: nullable(draft.email),
        gender: nullable(draft.gender),
        dateOfBirth: nullable(draft.dateOfBirth),
        preferredLanguageCode: nullable(draft.preferredLanguageCode),
        addressLine1: nullable(draft.addressLine1),
        addressLine2: nullable(draft.addressLine2),
        locality: nullable(draft.locality),
        administrativeArea: nullable(draft.administrativeArea),
        postalCode: nullable(draft.postalCode),
        notes: nullable(draft.notes),
        ...(customer ? { versionNumber: customer.versionNumber } : {}),
      };

      const savedCustomer = customer
        ? await updateCustomer(token, customer.id, payload)
        : await createCustomer(token, payload);

      onSaved(savedCustomer);
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to save customer')),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  const phoneHint = phoneRequirement(options, t);

  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={requestClose}>
      <section
        aria-busy={isSubmitting}
        aria-labelledby="customer-editor-title"
        aria-modal="true"
        className="editor-panel customer-editor"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">{t('Customer profile')}</span>
            <h2 id="customer-editor-title">{isEditing ? t('Edit customer') : t('Add customer')}</h2>
            <p>{t('Store contact, preference and address details in one salon profile.')}</p>
          </div>
          <ActionButton
            aria-label={t('Close customer form')}
            className="icon-button"
            disabled={isSubmitting}
            onClick={requestClose}
            type="button"
          >
            <Icon name="close" size={20} />
          </ActionButton>
        </header>

        {error && <InlineAlert title={error.title} message={error.message} />}

        <form className="editor-form customer-form" onSubmit={handleSubmit}>
          <ImageUploadField
            label={t('Customer photo')}
            onChange={(photoUrl) => updateDraft('photoUrl', photoUrl)}
            purpose="customer"
            token={token}
            value={draft.photoUrl}
          />
          <section className="customer-form-section">
            <header>
              <h3>{t('Basic information')}</h3>
              <p>{t('Customer code is generated automatically after save.')}</p>
            </header>

            <div className="form-grid form-grid--two">
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'fullName')}
                htmlFor="customer-full-name"
                label={t('Full name')}
              >
                <TextInput
                  autoFocus
                  disabled={isSubmitting}
                  id="customer-full-name"
                  maxLength={160}
                  onChange={(event) => updateDraft('fullName', event.target.value)}
                  placeholder={t('Customer full name')}
                  required
                  value={draft.fullName}
                />
              </Field>

              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'gender')}
                htmlFor="customer-gender"
                label={t('Gender')}
                optional
              >
                <span className="select-shell">
                  <SelectInput
                    disabled={isSubmitting}
                    id="customer-gender"
                    onChange={(event) => updateDraft('gender', event.target.value)}
                    value={draft.gender}
                  >
                    <option value="">{t('Not specified')}</option>
                    <option value="FEMALE">{t('Female')}</option>
                    <option value="MALE">{t('Male')}</option>
                    <option value="OTHER">{t('Other')}</option>
                    <option value="PREFER_NOT_TO_SAY">{t('Prefer not to say')}</option>
                  </SelectInput>
                </span>
              </Field>
            </div>

            <div className="form-grid form-grid--two">
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'dateOfBirth')}
                htmlFor="customer-date-of-birth"
                label={t('Date of birth')}
                optional
              >
                <DateInput
                  disabled={isSubmitting}
                  id="customer-date-of-birth"
                  max={today}
                  onChange={(isoDate) => updateDraft('dateOfBirth', isoDate)}
                  type="date"
                  value={draft.dateOfBirth}
                />
              </Field>

              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'preferredLanguageCode')}
                htmlFor="customer-language"
                label={t('Preferred language')}
                optional
              >
                <span className="select-shell">
                  <SelectInput
                    disabled={isSubmitting}
                    id="customer-language"
                    onChange={(event) => updateDraft('preferredLanguageCode', event.target.value)}
                    value={draft.preferredLanguageCode}
                  >
                    <option value="">{t('No preference')}</option>
                    {options.languages.map((language) => (
                      <option key={language.code} value={language.code}>
                        {language.name} — {language.nativeName}
                      </option>
                    ))}
                  </SelectInput>
                </span>
              </Field>
            </div>
          </section>

          <section className="customer-form-section">
            <header>
              <h3>{t('Contact')}</h3>
              <p>{phoneHint}</p>
            </header>

            <div className="form-grid form-grid--two">
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'mobile') ?? (mobileError ? t(mobileError) : undefined)}
                htmlFor="customer-mobile"
                label={t('Mobile number')}
              >
                <div className="phone-input-group">
                  <span>{options.phoneCountryCode}</span>
                  <TextInput
                    disabled={isSubmitting}
                    id="customer-mobile"
                    inputMode="numeric"
                    maxLength={options.phoneMaxLength ?? 30}
                    pattern="[0-9]*"
                    onChange={(event) => updateDraft('mobile', normalizePhoneInput(event.target.value, options))}
                    placeholder={t('Mobile number')}
                    required
                    value={draft.mobile}
                  />
                </div>
              </Field>

              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'whatsApp') ?? (whatsAppError ? t(whatsAppError) : undefined)}
                htmlFor="customer-whatsapp"
                label={t('WhatsApp number')}
                optional
              >
                <div className="phone-input-group">
                  <span>{options.phoneCountryCode}</span>
                  <TextInput
                    disabled={isSubmitting}
                    id="customer-whatsapp"
                    inputMode="numeric"
                    maxLength={options.phoneMaxLength ?? 30}
                    pattern="[0-9]*"
                    onChange={(event) => updateDraft('whatsApp', normalizePhoneInput(event.target.value, options))}
                    placeholder={t('Leave blank if not provided')}
                    value={draft.whatsApp}
                  />
                </div>
              </Field>
            </div>

            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'email')}
              htmlFor="customer-email"
              label={t('Email')}
              optional
            >
              <TextInput
                autoComplete="email"
                disabled={isSubmitting}
                id="customer-email"
                maxLength={254}
                onChange={(event) => updateDraft('email', event.target.value)}
                placeholder="customer@example.com"
                type="email"
                value={draft.email}
              />
            </Field>
          </section>

          <section className="customer-form-section">
            <header>
              <h3>{t('Address')}</h3>
              <p>{t('Optional location details for future visits and communication.')}</p>
            </header>

            <div className="form-grid form-grid--two">
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'addressLine1')}
                htmlFor="customer-address-1"
                label={t('Address line 1')}
                optional
              >
                <TextInput
                  disabled={isSubmitting}
                  id="customer-address-1"
                  maxLength={250}
                  onChange={(event) => updateDraft('addressLine1', event.target.value)}
                  value={draft.addressLine1}
                />
              </Field>

              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'addressLine2')}
                htmlFor="customer-address-2"
                label={t('Address line 2')}
                optional
              >
                <TextInput
                  disabled={isSubmitting}
                  id="customer-address-2"
                  maxLength={250}
                  onChange={(event) => updateDraft('addressLine2', event.target.value)}
                  value={draft.addressLine2}
                />
              </Field>
            </div>

            <div className="form-grid form-grid--three">
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'locality')}
                htmlFor="customer-locality"
                label={t('Area / locality')}
                optional
              >
                <TextInput
                  disabled={isSubmitting}
                  id="customer-locality"
                  maxLength={120}
                  onChange={(event) => updateDraft('locality', event.target.value)}
                  value={draft.locality}
                />
              </Field>

              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'administrativeArea')}
                htmlFor="customer-area"
                label={t('Governorate / state')}
                optional
              >
                <TextInput
                  disabled={isSubmitting}
                  id="customer-area"
                  maxLength={120}
                  onChange={(event) => updateDraft('administrativeArea', event.target.value)}
                  value={draft.administrativeArea}
                />
              </Field>

              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'postalCode')}
                htmlFor="customer-postal-code"
                label={t('Postal code')}
                optional
              >
                <TextInput
                  disabled={isSubmitting}
                  id="customer-postal-code"
                  maxLength={30}
                  onChange={(event) => updateDraft('postalCode', event.target.value)}
                  value={draft.postalCode}
                />
              </Field>
            </div>
          </section>

          <section className="customer-form-section">
            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'notes')}
              htmlFor="customer-notes"
              label={t('Internal notes')}
              optional
            >
              <TextAreaInput
                className="textarea-input"
                disabled={isSubmitting}
                id="customer-notes"
                maxLength={2000}
                onChange={(event) => updateDraft('notes', event.target.value)}
                placeholder={t('Preferences, sensitivities or internal service notes')}
                rows={4}
                value={draft.notes}
              />
            </Field>
          </section>

          <footer className="editor-panel__actions">
            <ActionButton
              disabled={isSubmitting}
              onClick={requestClose}
              type="button"
              variant="ghost"
            >
              {t('Cancel')}
            </ActionButton>
            <ActionButton isLoading={isSubmitting} type="submit">
              {isEditing ? t('Save customer') : t('Create customer')}
            </ActionButton>
          </footer>
        </form>
      </section>
    </div>
  );
}

function phoneRequirement(
  options: CustomerOptions,
  t: (source: string, values?: Record<string, string | number>) => string,
): string {
  if (
    options.phoneMinLength &&
    options.phoneMaxLength &&
    options.phoneMinLength === options.phoneMaxLength
  ) {
    return t('{prefix} numbers use {digits} local digits.', {
      prefix: options.phoneCountryCode,
      digits: options.phoneMinLength,
    });
  }

  if (options.phoneMinLength && options.phoneMaxLength) {
    return t('{prefix} numbers use {min}–{max} local digits.', {
      prefix: options.phoneCountryCode,
      min: options.phoneMinLength,
      max: options.phoneMaxLength,
    });
  }

  return t('Country prefix: {prefix}', { prefix: options.phoneCountryCode });
}

function localDateInputValue(date: Date): string {
  const localTime = new Date(date.getTime() - date.getTimezoneOffset() * 60_000);
  return localTime.toISOString().slice(0, 10);
}

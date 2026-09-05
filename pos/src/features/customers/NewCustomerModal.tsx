import { useEffect, useRef, useState, type FormEvent, type ReactNode } from 'react';
import { ApiError, apiRequest } from '../../shared/api/apiClient';
import type { PosLocale } from '../../core/locale';
import { newCustomerTranslations } from '../../core/i18n';

export type CreatedCustomer = { id: number; code: string; fullName: string; mobile: string };
type Draft = {
  fullName: string;
  mobile: string;
  whatsApp: string;
  email: string;
  gender: string;
  dateOfBirth: string;
  notes: string;
};
const emptyDraft: Draft = {
  fullName: '',
  mobile: '',
  whatsApp: '',
  email: '',
  gender: '',
  dateOfBirth: '',
  notes: '',
};
type PhoneRules = { phoneCountryCode: string; phoneMinLength: number | null; phoneMaxLength: number | null };

function normalizePhone(value: string, rules: PhoneRules | null): string {
  let digits = value.replace(/\D/g, '');
  const maximum = rules?.phoneMaxLength ?? 30;
  const prefix = rules?.phoneCountryCode.replace(/\D/g, '') ?? '';
  if (prefix && digits.startsWith(prefix) && digits.length > maximum) digits = digits.slice(prefix.length);
  return digits.slice(0, maximum);
}

export function NewCustomerModal({
  accessToken,
  canManage,
  locale,
  maxDate,
  onClose,
  onCreated,
}: {
  accessToken: string;
  canManage: boolean;
  locale: PosLocale;
  maxDate: string;
  onClose: () => void;
  onCreated: (customer: CreatedCustomer) => void;
}) {
  // Sare customer-form labels central 3-language localization source se aate hain.
  const labels = newCustomerTranslations[locale];
  const [draft, setDraft] = useState<Draft>(emptyDraft);
  const [error, setError] = useState<ApiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [phoneRules, setPhoneRules] = useState<PhoneRules | null>(null);
  const submitLock = useRef(false);

  useEffect(() => {
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    const closeOnEscape = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && !submitLock.current) onClose();
    };
    window.addEventListener('keydown', closeOnEscape);
    return () => {
      document.body.style.overflow = previousOverflow;
      window.removeEventListener('keydown', closeOnEscape);
    };
  }, [onClose]);

  useEffect(() => {
    let active = true;
    apiRequest<PhoneRules>('/api/customers/options', {}, accessToken)
      .then((result) => { if (active) setPhoneRules(result); })
      .catch((caught: unknown) => {
        if (active) setError(caught instanceof ApiError ? caught : new ApiError(0, labels.createFailed, labels.tryAgain));
      });
    return () => { active = false; };
  }, [accessToken, labels.createFailed, labels.tryAgain]);

  function update(field: keyof Draft, value: string) {
    setDraft((current) => ({ ...current, [field]: value }));
  }
  function requestClose() {
    if (!submitLock.current) onClose();
  }
  const fieldError = (name: string) =>
    error?.fieldErrors[name]?.[0] ?? error?.fieldErrors[name[0].toUpperCase() + name.slice(1)]?.[0];

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canManage || submitLock.current) return;

    const fullName = draft.fullName.trim();
    const mobile = draft.mobile.trim();
    // HTML required spaces ko valid maan leta hai; API hit se pehle trimmed identity ko validate karna zaroori hai.
    if (!fullName || !mobile) {
      setError(new ApiError(0, labels.requiredContact, labels.requiredContact));
      return;
    }
    if (phoneRules) {
      const minimum = phoneRules.phoneMinLength ?? 1;
      const maximum = phoneRules.phoneMaxLength ?? 30;
      if (mobile.length < minimum || mobile.length > maximum) {
        const message = `Enter ${minimum === maximum ? minimum : `${minimum}-${maximum}`} local mobile digits.`;
        setError(new ApiError(0, message, message));
        return;
      }
    }

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    const nullable = (value: string) => value.trim() || null;
    try {
      const customer = await apiRequest<CreatedCustomer>(
        '/api/customers',
        {
          method: 'POST',
          body: JSON.stringify({
            fullName,
            mobile,
            whatsApp: nullable(draft.whatsApp),
            email: nullable(draft.email),
            gender: nullable(draft.gender),
            dateOfBirth: nullable(draft.dateOfBirth),
            preferredLanguageCode: locale,
            addressLine1: null,
            addressLine2: null,
            locality: null,
            administrativeArea: null,
            postalCode: null,
            notes: nullable(draft.notes),
          }),
        },
        accessToken,
      );
      onCreated(customer);
    } catch (caught: unknown) {
      setError(
        caught instanceof ApiError ? caught : new ApiError(0, labels.createFailed, labels.tryAgain),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  return (
    <div className="pos-customer-modal-backdrop" onMouseDown={requestClose} role="presentation">
      <section
        aria-busy={isSubmitting}
        aria-labelledby="new-customer-title"
        aria-modal="true"
        className="pos-customer-modal"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header>
          <div>
            <small>{labels.eyebrow}</small>
            <h2 id="new-customer-title">{labels.title}</h2>
            <p>{labels.intro}</p>
          </div>
          <button
            aria-label={labels.close}
            disabled={isSubmitting}
            onClick={requestClose}
            type="button"
          >
            ×
          </button>
        </header>
        {(!canManage || error) && (
          <div className="pos-customer-modal__alert" role="alert">
            <strong>{!canManage ? labels.permission : error?.title}</strong>
            {error && <span>{error.message}</span>}
          </div>
        )}
        <form onSubmit={submit}>
          <div className="pos-customer-modal__body">
            <FormSection index="01" title={labels.identity}>
              <Field error={fieldError('fullName')} label={labels.name} required>
                <input
                  autoFocus
                  disabled={!canManage || isSubmitting}
                  maxLength={160}
                  onChange={(event) => update('fullName', event.target.value)}
                  required
                  value={draft.fullName}
                />
              </Field>
              <Field error={fieldError('gender')} label={labels.gender}>
                <select
                  disabled={!canManage || isSubmitting}
                  onChange={(event) => update('gender', event.target.value)}
                  value={draft.gender}
                >
                  <option value="">{labels.unspecified}</option>
                  <option value="FEMALE">{labels.female}</option>
                  <option value="MALE">{labels.male}</option>
                  <option value="OTHER">{labels.other}</option>
                </select>
              </Field>
              <Field error={fieldError('dateOfBirth')} label={labels.dob}>
                <input
                  disabled={!canManage || isSubmitting}
                  max={maxDate}
                  onChange={(event) => update('dateOfBirth', event.target.value)}
                  type="date"
                  value={draft.dateOfBirth}
                />
              </Field>
            </FormSection>
            <FormSection index="02" title={labels.contact}>
              <Field error={fieldError('mobile')} label={labels.mobile} required>
                <input
                  disabled={!canManage || isSubmitting}
                  inputMode="numeric"
                  maxLength={phoneRules?.phoneMaxLength ?? 30}
                  onChange={(event) => update('mobile', normalizePhone(event.target.value, phoneRules))}
                  pattern="[0-9]*"
                  required
                  value={draft.mobile}
                />
              </Field>
              <Field error={fieldError('whatsApp')} label={labels.whatsApp}>
                <input
                  disabled={!canManage || isSubmitting}
                  inputMode="numeric"
                  maxLength={phoneRules?.phoneMaxLength ?? 30}
                  onChange={(event) => update('whatsApp', normalizePhone(event.target.value, phoneRules))}
                  pattern="[0-9]*"
                  value={draft.whatsApp}
                />
              </Field>
              <Field error={fieldError('email')} label={labels.email}>
                <input
                  disabled={!canManage || isSubmitting}
                  maxLength={254}
                  onChange={(event) => update('email', event.target.value)}
                  type="email"
                  value={draft.email}
                />
              </Field>
            </FormSection>
            <FormSection index="03" title={labels.preferences} wide>
              <Field error={fieldError('notes')} label={labels.notes}>
                <textarea
                  disabled={!canManage || isSubmitting}
                  maxLength={2000}
                  onChange={(event) => update('notes', event.target.value)}
                  placeholder={labels.notesHint}
                  rows={5}
                  value={draft.notes}
                />
              </Field>
            </FormSection>
          </div>
          <footer>
            <button disabled={isSubmitting} onClick={requestClose} type="button">
              {labels.cancel}
            </button>
            <button disabled={!canManage || isSubmitting} type="submit">
              {isSubmitting ? labels.saving : labels.save}
            </button>
          </footer>
        </form>
      </section>
    </div>
  );
}

function FormSection({
  children,
  index,
  title,
  wide = false,
}: {
  children: ReactNode;
  index: string;
  title: string;
  wide?: boolean;
}) {
  return (
    <section className={wide ? 'is-wide' : ''}>
      <header>
        <span>{index}</span>
        <h3>{title}</h3>
      </header>
      <div>{children}</div>
    </section>
  );
}
function Field({
  children,
  error,
  label,
  required = false,
}: {
  children: ReactNode;
  error?: string;
  label: string;
  required?: boolean;
}) {
  return (
    <label className={error ? 'has-error' : ''}>
      <span>
        {label}
        {required && <b>*</b>}
      </span>
      {children}
      {error && <small>{error}</small>}
    </label>
  );
}

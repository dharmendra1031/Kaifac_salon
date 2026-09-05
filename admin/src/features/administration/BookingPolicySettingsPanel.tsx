import { type FormEvent, useEffect, useMemo, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { FilterBar, SaveBar } from '../../shared/AdminSystem';
import { ActionButton, Field, InlineAlert, SelectInput, TextInput } from '../../shared/ui';
import { updateBookingPolicy } from './foundationSettingsApi';
import type { BookingPolicySettings } from './foundationSettingsTypes';

interface Props {
  token: string;
  policies: BookingPolicySettings[];
  onChanged: () => void;
}

export function BookingPolicySettingsPanel({ token, policies, onChanged }: Props) {
  const { t } = useLocale();
  const [branchId, setBranchId] = useState<number | null>(policies[0]?.branchId ?? null);
  const selected = useMemo(
    () => policies.find((item) => item.branchId === branchId) ?? policies[0] ?? null,
    [branchId, policies],
  );
  const [draft, setDraft] = useState<BookingPolicySettings | null>(selected);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const lock = useRef(false);

  useEffect(() => {
    setDraft(selected ? { ...selected } : null);
    if (selected && selected.branchId !== branchId) setBranchId(selected.branchId);
    setError(null);
    setNotice(null);
  }, [branchId, selected]);

  if (!draft)
    return (
      <p className="administration-empty">
        {t('Create a branch before configuring online booking.')}
      </p>
    );

  const valid =
    draft.minimumNoticeMinutes >= 0 &&
    draft.minimumNoticeMinutes <= 43200 &&
    draft.maximumAdvanceDays >= 1 &&
    draft.maximumAdvanceDays <= 730 &&
    draft.cancellationNoticeMinutes >= 0 &&
    draft.cancellationNoticeMinutes <= 43200 &&
    draft.rescheduleNoticeMinutes >= 0 &&
    draft.rescheduleNoticeMinutes <= 43200 &&
    draft.depositValue >= 0 &&
    (draft.depositType !== 'PERCENTAGE' || draft.depositValue <= 100) &&
    (draft.staffSelectionMode !== 'HIDDEN' || draft.allowAnyEmployee) &&
    (draft.depositType === 'NONE' ||
      draft.depositValue === 0 ||
      draft.paymentMode !== 'PAY_AT_SALON');

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const current = draft;
    if (!current || !valid || lock.current) return;
    lock.current = true;
    setSaving(true);
    setError(null);
    setNotice(null);
    try {
      const saved = await updateBookingPolicy(token, current);
      setDraft(saved);
      setNotice(t('Online booking policy saved.'));
      onChanged();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to save online booking policy')),
      );
    } finally {
      lock.current = false;
      setSaving(false);
    }
  }

  const number = (value: string) => (Number.isFinite(Number(value)) ? Number(value) : 0);
  const bool = (value: string) => value === 'true';

  return (
    <form className="foundation-settings-panel" onSubmit={submit}>
      <FilterBar
        summary={
          draft.onlineBookingEnabled ? t('Online booking enabled') : t('Online booking disabled')
        }
      >
        <Field htmlFor="booking-policy-branch" label={t('Branch')}>
          <SelectInput
            id="booking-policy-branch"
            value={branchId ?? ''}
            onChange={(event) =>
              setBranchId(event.target.value ? Number(event.target.value) : null)
            }
          >
            {policies.map((item) => (
              <option key={item.branchId} value={item.branchId}>
                {item.branchName} · {item.branchCode}
              </option>
            ))}
          </SelectInput>
        </Field>
      </FilterBar>
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}
      {!valid && (
        <InlineAlert
          title={t('Invalid booking policy')}
          message={t('Check notice windows, advance days and deposit limits.')}
        />
      )}
      <fieldset disabled={saving}>
        <div className="administration-form__grid administration-form__grid--three">
          <Field htmlFor="booking-enabled" label={t('Online booking')}>
            <SelectInput
              id="booking-enabled"
              value={String(draft.onlineBookingEnabled)}
              onChange={(e) => setDraft({ ...draft, onlineBookingEnabled: bool(e.target.value) })}
            >
              <option value="true">{t('Enabled')}</option>
              <option value="false">{t('Disabled')}</option>
            </SelectInput>
          </Field>
          <Field htmlFor="booking-staff-mode" label={t('Staff selection')}>
            <SelectInput
              id="booking-staff-mode"
              value={draft.staffSelectionMode}
              onChange={(e) =>
                setDraft({
                  ...draft,
                  staffSelectionMode: e.target.value as BookingPolicySettings['staffSelectionMode'],
                })
              }
            >
              <option value="REQUIRED">{t('Required')}</option>
              <option value="OPTIONAL">{t('Optional')}</option>
              <option value="HIDDEN">{t('Hidden')}</option>
            </SelectInput>
          </Field>
          <Field htmlFor="booking-any-staff" label={t('Any available staff')}>
            <SelectInput
              id="booking-any-staff"
              value={String(draft.allowAnyEmployee)}
              onChange={(e) => setDraft({ ...draft, allowAnyEmployee: bool(e.target.value) })}
            >
              <option value="true">{t('Allowed')}</option>
              <option value="false">{t('Not allowed')}</option>
            </SelectInput>
          </Field>
          <Field htmlFor="booking-payment" label={t('Payment mode')}>
            <SelectInput
              id="booking-payment"
              value={draft.paymentMode}
              onChange={(e) =>
                setDraft({
                  ...draft,
                  paymentMode: e.target.value as BookingPolicySettings['paymentMode'],
                })
              }
            >
              <option value="PAY_AT_SALON">{t('Pay at salon')}</option>
              <option value="ONLINE">{t('Online')}</option>
              <option value="BOTH">{t('Both')}</option>
            </SelectInput>
          </Field>
          <Field htmlFor="booking-deposit-type" label={t('Deposit type')}>
            <SelectInput
              id="booking-deposit-type"
              value={draft.depositType}
              onChange={(e) =>
                setDraft({
                  ...draft,
                  depositType: e.target.value as BookingPolicySettings['depositType'],
                  depositValue: e.target.value === 'NONE' ? 0 : draft.depositValue,
                })
              }
            >
              <option value="NONE">{t('None')}</option>
              <option value="PERCENTAGE">{t('Percentage')}</option>
              <option value="FIXED">{t('Fixed amount')}</option>
            </SelectInput>
          </Field>
          <Field htmlFor="booking-deposit-value" label={t('Deposit value')}>
            <TextInput
              disabled={draft.depositType === 'NONE'}
              id="booking-deposit-value"
              min="0"
              max={draft.depositType === 'PERCENTAGE' ? '100' : undefined}
              type="number"
              value={draft.depositValue}
              onChange={(e) => setDraft({ ...draft, depositValue: number(e.target.value) })}
            />
          </Field>
          <Field htmlFor="booking-confirmation" label={t('Confirmation')}>
            <SelectInput
              id="booking-confirmation"
              value={draft.confirmationMode}
              onChange={(e) =>
                setDraft({
                  ...draft,
                  confirmationMode: e.target.value as BookingPolicySettings['confirmationMode'],
                })
              }
            >
              <option value="AUTOMATIC">{t('Automatic')}</option>
              <option value="APPROVAL_REQUIRED">{t('Approval required')}</option>
            </SelectInput>
          </Field>
          <Field htmlFor="booking-min-notice" label={t('Minimum booking notice (minutes)')}>
            <TextInput
              id="booking-min-notice"
              min="0"
              max="43200"
              type="number"
              value={draft.minimumNoticeMinutes}
              onChange={(e) => setDraft({ ...draft, minimumNoticeMinutes: number(e.target.value) })}
            />
          </Field>
          <Field htmlFor="booking-max-days" label={t('Maximum advance days')}>
            <TextInput
              id="booking-max-days"
              min="1"
              max="730"
              type="number"
              value={draft.maximumAdvanceDays}
              onChange={(e) => setDraft({ ...draft, maximumAdvanceDays: number(e.target.value) })}
            />
          </Field>
          <Field htmlFor="booking-cancel-notice" label={t('Cancellation notice (minutes)')}>
            <TextInput
              id="booking-cancel-notice"
              min="0"
              max="43200"
              type="number"
              value={draft.cancellationNoticeMinutes}
              onChange={(e) =>
                setDraft({ ...draft, cancellationNoticeMinutes: number(e.target.value) })
              }
            />
          </Field>
          <Field htmlFor="booking-reschedule-notice" label={t('Reschedule notice (minutes)')}>
            <TextInput
              id="booking-reschedule-notice"
              min="0"
              max="43200"
              type="number"
              value={draft.rescheduleNoticeMinutes}
              onChange={(e) =>
                setDraft({ ...draft, rescheduleNoticeMinutes: number(e.target.value) })
              }
            />
          </Field>
          <Field htmlFor="booking-coupons" label={t('Coupons')}>
            <SelectInput
              id="booking-coupons"
              value={String(draft.couponsEnabled)}
              onChange={(e) => setDraft({ ...draft, couponsEnabled: bool(e.target.value) })}
            >
              <option value="true">{t('Enabled')}</option>
              <option value="false">{t('Disabled')}</option>
            </SelectInput>
          </Field>
          <Field htmlFor="booking-loyalty" label={t('Loyalty')}>
            <SelectInput
              id="booking-loyalty"
              value={String(draft.loyaltyEnabled)}
              onChange={(e) => setDraft({ ...draft, loyaltyEnabled: bool(e.target.value) })}
            >
              <option value="true">{t('Enabled')}</option>
              <option value="false">{t('Disabled')}</option>
            </SelectInput>
          </Field>
        </div>
      </fieldset>
      <SaveBar
        message={t('These values control the customer booking flow for the selected branch.')}
        primaryAction={
          <ActionButton disabled={!valid} isLoading={saving} type="submit">
            {t('Save booking policy')}
          </ActionButton>
        }
      />
    </form>
  );
}

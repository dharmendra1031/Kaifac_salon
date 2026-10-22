import { type FormEvent, useMemo, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import {
  FormCard,
  IndexCell,
  IndexRow,
  IndexTable,
  SaveBar,
  StatusBadge,
} from '../../shared/AdminSystem';
import { focusField, focusFirstErrorField } from '../../shared/formFocus';
import { normalizePhoneInput, phoneLengthError, type PhoneRules } from '../../shared/phone';
import { revealEditor } from '../../shared/revealEditor';
import { Field, InlineAlert, TextInput, ActionButton } from '../../shared/ui';
import { ImageUploadField } from '../../shared/ImageUploadField';
import { ImageGalleryUploadField } from '../../shared/ImageGalleryUploadField';
import {
  changeAdministrationBranchStatus,
  createAdministrationBranch,
  updateAdministrationBranch,
} from './administrationApi';
import type { AdministrationBranch } from './administrationTypes';

interface BranchAdministrationPanelProps {
  token: string;
  branches: AdministrationBranch[];
  canManage: boolean;
  onChanged: () => void;
  phoneRules: PhoneRules;
}

type BranchDraft = Omit<AdministrationBranch, 'id' | 'countryCode'> & {
  id: number | null;
};

const emptyDraft: BranchDraft = {
  id: null,
  code: '',
  name: '',
  posNo: 1,
  monthlySalesTarget: null,
  coverImageUrl: '',
  galleryImageUrlsJson: null,
  phone: '',
  email: '',
  addressLine1: '',
  addressLine2: '',
  locality: '',
  administrativeArea: '',
  postalCode: '',
  timeZoneId: 'Asia/Kuwait',
  isActive: true,
  versionNumber: 0,
};

const branchFieldIds = {
  code: 'branch-code',
  name: 'branch-name',
  posNo: 'branch-pos-no',
  monthlySalesTarget: 'branch-monthly-sales-target',
  phone: 'branch-phone',
  email: 'branch-email',
  timeZoneId: 'branch-timezone',
  postalCode: 'branch-postal',
  addressLine1: 'branch-address-1',
  addressLine2: 'branch-address-2',
  locality: 'branch-locality',
  administrativeArea: 'branch-area',
} satisfies Record<string, string>;

function optionalText(value: string | null | undefined): string | null {
  const normalized = value?.trim() ?? '';
  return normalized.length > 0 ? normalized : null;
}

export function BranchAdministrationPanel({
  token,
  branches,
  canManage,
  onChanged,
  phoneRules,
}: BranchAdministrationPanelProps) {
  const navigate = useNavigate();
  const { session, signOut } = useAuth();
  const { t, locale } = useLocale();
  const [draft, setDraft] = useState<BranchDraft>(emptyDraft);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = draft.id !== null;
  const activeCount = useMemo(
    () => branches.filter((branch) => branch.isActive).length,
    [branches],
  );
  const normalizedPhone = draft.phone?.trim() ?? '';
  const canSubmit =
    canManage &&
    /^[A-Za-z0-9_-]+$/.test(draft.code.trim()) &&
    draft.name.trim().length > 0 &&
    Number.isInteger(draft.posNo) &&
    draft.posNo >= 1 &&
    draft.posNo <= 999999 &&
    (draft.monthlySalesTarget == null ||
      (Number.isFinite(draft.monthlySalesTarget) && draft.monthlySalesTarget >= 0 &&
        Math.abs(draft.monthlySalesTarget * 1000 - Math.round(draft.monthlySalesTarget * 1000)) < 0.000001)) &&
    draft.timeZoneId.trim().length > 0 &&
    phoneLengthError(normalizedPhone, phoneRules) === null;

  function fieldError(fieldName: string): string | undefined {
    const message = getFieldError(error?.fieldErrors ?? {}, fieldName);
    return message ? t(message) : undefined;
  }

  function edit(branch: AdministrationBranch) {
    if (isSubmitting) return;
    setError(null);
    setNotice(null);
    setDraft({
      id: branch.id,
      code: branch.code,
      name: branch.name,
      posNo: branch.posNo,
      monthlySalesTarget: branch.monthlySalesTarget ?? null,
      coverImageUrl: branch.coverImageUrl ?? '',
      galleryImageUrlsJson: branch.galleryImageUrlsJson ?? null,
      phone: branch.phone ?? '',
      email: branch.email ?? '',
      addressLine1: branch.addressLine1 ?? '',
      addressLine2: branch.addressLine2 ?? '',
      locality: branch.locality ?? '',
      administrativeArea: branch.administrativeArea ?? '',
      postalCode: branch.postalCode ?? '',
      timeZoneId: branch.timeZoneId,
      isActive: branch.isActive,
      versionNumber: branch.versionNumber,
    });
    revealEditor('branch-editor-workspace', 'branch-code');
  }

  function reset(focusCode = false) {
    if (isSubmitting) return;
    setDraft(emptyDraft);
    setError(null);
    setNotice(null);
    if (focusCode) {
      focusField('branch-code');
      revealEditor('branch-editor-workspace', 'branch-code');
    }
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canSubmit || submitLock.current) return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);

    const normalized = {
      code: draft.code.trim(),
      name: draft.name.trim(),
      posNo: draft.posNo,
      monthlySalesTarget: draft.monthlySalesTarget ?? null,
      coverImageUrl: optionalText(draft.coverImageUrl),
      galleryImageUrlsJson: draft.galleryImageUrlsJson,
      phone: optionalText(draft.phone),
      email: optionalText(draft.email),
      addressLine1: optionalText(draft.addressLine1),
      addressLine2: optionalText(draft.addressLine2),
      locality: optionalText(draft.locality),
      administrativeArea: optionalText(draft.administrativeArea),
      postalCode: optionalText(draft.postalCode),
      timeZoneId: draft.timeZoneId.trim(),
    };

    try {
      if (draft.id !== null) {
        await updateAdministrationBranch(token, {
          ...normalized,
          id: draft.id,
          countryCode: null,
          isActive: draft.isActive,
          versionNumber: draft.versionNumber,
        });
        setNotice(t('Branch details updated.'));
      } else {
        await createAdministrationBranch(token, normalized);
        setNotice(t('Branch created and your owner access was added.'));
      }
      setDraft(emptyDraft);
      onChanged();
    } catch (requestError) {
      const apiError =
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to save branch'));
      setError(apiError);
      focusFirstErrorField(apiError.fieldErrors, branchFieldIds);
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  async function toggleStatus(branch: AdministrationBranch) {
    if (!canManage || submitLock.current || (branch.isActive && activeCount <= 1)) return;
    const action = t(branch.isActive ? 'Deactivate' : 'Activate');
    if (!window.confirm(t('{action} {name}?', { action, name: branch.name }))) return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      await changeAdministrationBranchStatus(token, branch);
      const currentBranchId =
        session?.user.currentBranchId ?? session?.user.defaultBranchId ?? null;
      const deactivatedCurrentBranch = branch.isActive && branch.id === currentBranchId;
      if (deactivatedCurrentBranch) {
        signOut();
        navigate('/login', { replace: true });
        return;
      }
      setNotice(t(branch.isActive ? 'Branch deactivated.' : 'Branch activated.'));
      if (draft.id === branch.id) setDraft(emptyDraft);
      onChanged();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to change branch status')),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  const selectedBranch = branches.find((branch) => branch.id === draft.id);

  return (
    <div className="admin-resource-editor administration-branches-panel">
      <div>
        <div className="administration-panel-heading">
          <div>
            <h2>{t('{count} branches', { count: branches.length })}</h2>
            <p>
              {t('{count} active branches are available for user assignment.', {
                count: activeCount,
              })}
            </p>
          </div>
          {canManage && (
            <ActionButton
              disabled={isSubmitting}
              onClick={() => reset(true)}
              type="button"
              variant="primary"
            >
              {t('New Branch')}
            </ActionButton>
          )}
        </div>
        <IndexTable
          ariaLabel={t('Branch directory')}
          className="admin-resource-editor__index"
          columns="minmax(220px, 1fr) 90px"
          empty={t('No branches found.')}
          headers={[t('Branch'), t('Status')]}
        >
          {branches.map((branch) => (
            <IndexRow
              className={draft.id === branch.id ? 'is-selected' : ''}
              key={branch.id}
              onClick={() => edit(branch)}
            >
              <IndexCell>
                <strong>{branch.name}</strong>
                <small>
                  {branch.code} · {branch.timeZoneId}
                </small>
                <small>
                  {[branch.locality, branch.administrativeArea, branch.countryCode]
                    .filter(Boolean)
                    .join(', ') || t('Address not configured')}
                </small>
              </IndexCell>
              <IndexCell>
                <StatusBadge tone={branch.isActive ? 'success' : 'neutral'}>
                  {t(branch.isActive ? 'Active' : 'Inactive')}
                </StatusBadge>
              </IndexCell>
            </IndexRow>
          ))}
        </IndexTable>
      </div>

      <form className="admin-resource-editor__workspace" id="branch-editor-workspace" onSubmit={submit}>
        <FormCard
          title={isEditing ? draft.name || t('Branch details') : t('New salon branch')}
          description={t(
            isEditing ? 'Edit branch contact, address and timezone.' : 'Create a new salon branch.',
          )}
        >
          {canManage && (
            <>
              <ImageUploadField
                label={t('Branch cover photo')}
                onChange={(coverImageUrl) => setDraft({ ...draft, coverImageUrl })}
                purpose="branch"
                token={token}
                value={draft.coverImageUrl ?? ''}
              />
              <ImageGalleryUploadField
                label={t('Branch gallery')}
                onChange={(paths) =>
                  setDraft({
                    ...draft,
                    galleryImageUrlsJson: paths.length ? JSON.stringify(paths) : null,
                  })
                }
                purpose="branch"
                token={token}
                values={parseImageUrls(draft.galleryImageUrlsJson)}
              />
            </>
          )}
          {activeCount <= 1 && (
            <InlineAlert
              title={t('Last active branch protected')}
              message={t(
                'Create or activate another branch before deactivating the last active branch.',
              )}
              tone="info"
            />
          )}
          {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
          {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

          <fieldset disabled={isSubmitting || !canManage}>
            <div className="administration-form__grid">
              <Field htmlFor="branch-code" label={t('Branch code')} error={fieldError('code')}>
                <TextInput
                  id="branch-code"
                  maxLength={50}
                  pattern="[A-Za-z0-9_-]+"
                  required
                  value={draft.code}
                  onChange={(event) => setDraft({ ...draft, code: event.target.value })}
                />
              </Field>
              <Field htmlFor="branch-name" label={t('Branch name')} error={fieldError('name')}>
                <TextInput
                  id="branch-name"
                  maxLength={160}
                  required
                  value={draft.name}
                  onChange={(event) => setDraft({ ...draft, name: event.target.value })}
                />
              </Field>
              <Field htmlFor="branch-pos-no" label={t('POS No.')} error={fieldError('posNo')}>
                <TextInput
                  id="branch-pos-no"
                  type="number"
                  inputMode="numeric"
                  min={1}
                  max={999999}
                  step={1}
                  required
                  value={Number.isNaN(draft.posNo) ? '' : draft.posNo}
                  onChange={(event) =>
                    setDraft({ ...draft, posNo: event.target.valueAsNumber })
                  }
                />
              </Field>
              <Field htmlFor="branch-monthly-sales-target" label={locale === 'ar' ? 'هدف المبيعات الشهري (د.ك)' : t('Monthly Sales Target (KWD)')} optional error={fieldError('monthlySalesTarget')}>
                <TextInput
                  id="branch-monthly-sales-target"
                  type="number"
                  inputMode="decimal"
                  min={0}
                  step={0.001}
                  value={draft.monthlySalesTarget ?? ''}
                  onChange={(event) =>
                    setDraft({ ...draft, monthlySalesTarget: event.target.value === '' ? null : event.target.valueAsNumber })
                  }
                />
              </Field>
              <Field htmlFor="branch-phone" label={t('Phone')} optional error={fieldError('phone')}>
                <TextInput
                  autoComplete="off"
                  id="branch-phone"
                  inputMode="numeric"
                  maxLength={phoneRules.phoneMaxLength ?? 30}
                  pattern="[0-9]*"
                  value={draft.phone ?? ''}
                  onChange={(event) =>
                    setDraft({ ...draft, phone: normalizePhoneInput(event.target.value, phoneRules) })
                  }
                />
              </Field>
              <Field htmlFor="branch-email" label={t('Email')} optional error={fieldError('email')}>
                <TextInput
                  id="branch-email"
                  type="email"
                  value={draft.email ?? ''}
                  onChange={(event) => setDraft({ ...draft, email: event.target.value })}
                />
              </Field>
              <Field
                htmlFor="branch-timezone"
                label={t('Timezone')}
                error={fieldError('timeZoneId')}
              >
                <TextInput
                  id="branch-timezone"
                  required
                  value={draft.timeZoneId}
                  onChange={(event) => setDraft({ ...draft, timeZoneId: event.target.value })}
                />
              </Field>
              <Field
                htmlFor="branch-postal"
                label={t('Postal code')}
                optional
                error={fieldError('postalCode')}
              >
                <TextInput
                  id="branch-postal"
                  value={draft.postalCode ?? ''}
                  onChange={(event) => setDraft({ ...draft, postalCode: event.target.value })}
                />
              </Field>
            </div>
            <Field
              htmlFor="branch-address-1"
              label={t('Address line 1')}
              optional
              error={fieldError('addressLine1')}
            >
              <TextInput
                id="branch-address-1"
                value={draft.addressLine1 ?? ''}
                onChange={(event) => setDraft({ ...draft, addressLine1: event.target.value })}
              />
            </Field>
            <Field
              htmlFor="branch-address-2"
              label={t('Address line 2')}
              optional
              error={fieldError('addressLine2')}
            >
              <TextInput
                id="branch-address-2"
                value={draft.addressLine2 ?? ''}
                onChange={(event) => setDraft({ ...draft, addressLine2: event.target.value })}
              />
            </Field>
            <div className="administration-form__grid">
              <Field
                htmlFor="branch-locality"
                label={t('Locality')}
                optional
                error={fieldError('locality')}
              >
                <TextInput
                  id="branch-locality"
                  value={draft.locality ?? ''}
                  onChange={(event) => setDraft({ ...draft, locality: event.target.value })}
                />
              </Field>
              <Field
                htmlFor="branch-area"
                label={t('Administrative area')}
                optional
                error={fieldError('administrativeArea')}
              >
                <TextInput
                  id="branch-area"
                  value={draft.administrativeArea ?? ''}
                  onChange={(event) =>
                    setDraft({ ...draft, administrativeArea: event.target.value })
                  }
                />
              </Field>
            </div>
          </fieldset>
        </FormCard>

        {canManage && (
          <SaveBar
            message={t(
              isEditing
                ? 'Save branch details and operational settings.'
                : 'Create the new salon branch.',
            )}
            primaryAction={
              <ActionButton disabled={!canSubmit} isLoading={isSubmitting} type="submit">
                {t(isEditing ? 'Save changes' : 'Create branch')}
              </ActionButton>
            }
            secondaryActions={
              isEditing ? (
                <>
                  <ActionButton
                    disabled={isSubmitting}
                    onClick={() => reset()}
                    type="button"
                    variant="secondary"
                  >
                    {t('Cancel')}
                  </ActionButton>
                  {selectedBranch && (
                    <ActionButton
                      disabled={isSubmitting || (selectedBranch.isActive && activeCount <= 1)}
                      onClick={() => void toggleStatus(selectedBranch)}
                      type="button"
                      variant="ghost"
                    >
                      {t(selectedBranch.isActive ? 'Deactivate' : 'Activate')}
                    </ActionButton>
                  )}
                </>
              ) : undefined
            }
          />
        )}
      </form>
    </div>
  );
}

function parseImageUrls(value?: string | null): string[] {
  try {
    return value ? (JSON.parse(value) as string[]) : [];
  } catch {
    return [];
  }
}

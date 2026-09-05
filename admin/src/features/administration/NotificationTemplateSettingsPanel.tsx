import { type FormEvent, useEffect, useMemo, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import {
  FormCard,
  IndexCell,
  IndexRow,
  IndexTable,
  SaveBar,
  StatusBadge,
} from '../../shared/AdminSystem';
import {
  Field,
  InlineAlert,
  TextInput,
  ActionButton,
  SelectInput,
  TextAreaInput,
} from '../../shared/ui';
import { ImageUploadField } from '../../shared/ImageUploadField';
import { revealEditor } from '../../shared/revealEditor';
import {
  changeNotificationTemplateStatus,
  createNotificationTemplate,
  updateNotificationTemplate,
} from './foundationSettingsApi';
import type { AdministrationLanguage } from './administrationTypes';
import type {
  BranchSettingsOverride,
  NotificationTemplateSetting,
} from './foundationSettingsTypes';

interface NotificationTemplateSettingsPanelProps {
  token: string;
  templates: NotificationTemplateSetting[];
  languages: AdministrationLanguage[];
  branchSettings: BranchSettingsOverride[];
  onChanged: () => void;
}

interface TemplateDraft {
  id: number | null;
  scopeType: 'SALON' | 'BRANCH';
  branchId: number | null;
  languageId: number | null;
  code: string;
  channel: 'WHATSAPP' | 'SMS' | 'PUSH';
  subject: string;
  bannerImageUrl: string;
  body: string;
  versionNumber: number;
}

const emptyDraft: TemplateDraft = {
  id: null,
  scopeType: 'SALON',
  branchId: null,
  languageId: null,
  code: '',
  channel: 'WHATSAPP',
  subject: '',
  bannerImageUrl: '',
  body: '',
  versionNumber: 0,
};

export function NotificationTemplateSettingsPanel({
  token,
  templates,
  languages,
  branchSettings,
  onChanged,
}: NotificationTemplateSettingsPanelProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<TemplateDraft>({
    ...emptyDraft,
    languageId: languages[0]?.id ?? null,
  });
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = draft.id !== null;
  const activeBranches = useMemo(
    () => branchSettings.filter((branch) => branch.branchIsActive),
    [branchSettings],
  );
  const languageIsAvailable =
    draft.languageId !== null && languages.some((language) => language.id === draft.languageId);
  const branchIsAvailable =
    draft.scopeType === 'SALON' ||
    (draft.branchId !== null &&
      activeBranches.some((branch) => branch.branchId === draft.branchId));

  useEffect(() => {
    if (draft.id === null && !languages.some((language) => language.id === draft.languageId)) {
      setDraft((current) => ({ ...current, languageId: languages[0]?.id ?? null }));
    }
  }, [draft.id, draft.languageId, languages]);

  function resetDraft(clearMessages = true) {
    setDraft({ ...emptyDraft, languageId: languages[0]?.id ?? null });
    if (clearMessages) {
      setError(null);
      setNotice(null);
    }
    revealEditor('notification-template-editor-workspace', 'notification-code');
  }

  function edit(template: NotificationTemplateSetting) {
    if (isSubmitting) return;
    setError(null);
    setNotice(null);
    setDraft({
      id: template.id,
      scopeType: template.scopeType,
      branchId: template.branchId ?? null,
      languageId: template.languageId,
      code: template.code,
      channel: template.channel,
      subject: template.subject ?? '',
      bannerImageUrl: template.bannerImageUrl ?? '',
      body: template.body,
      versionNumber: template.versionNumber,
    });
    revealEditor('notification-template-editor-workspace', 'notification-code');
  }

  async function run(
    operation: () => Promise<unknown>,
    message: string,
    resetAfterSuccess: boolean,
  ): Promise<boolean> {
    if (submitLock.current) return false;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      await operation();
      setNotice(message);
      if (resetAfterSuccess) resetDraft(false);
      onChanged();
      return true;
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to update notification template')),
      );
      return false;
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!languageIsAvailable || !branchIsAvailable || draft.languageId === null) return;
    const languageId = draft.languageId;
    if (isEditing) {
      const existing = templates.find((template) => template.id === draft.id);
      if (!existing) {
        setError(
          new ApiError(409, t('Notification template changed'), t('Refresh and try again.')),
        );
        return;
      }
      void run(
        () =>
          updateNotificationTemplate(token, {
            ...existing,
            scopeType: draft.scopeType,
            branchId: draft.scopeType === 'BRANCH' ? draft.branchId : null,
            languageId,
            code: draft.code,
            channel: draft.channel,
            subject: draft.subject.trim() || null,
            bannerImageUrl: draft.bannerImageUrl.trim() || null,
            body: draft.body,
            versionNumber: draft.versionNumber,
          }),
        t('Notification template updated.'),
        true,
      );
    } else {
      void run(
        () =>
          createNotificationTemplate(token, {
            scopeType: draft.scopeType,
            branchId: draft.scopeType === 'BRANCH' ? draft.branchId : null,
            languageId,
            code: draft.code,
            channel: draft.channel,
            subject: draft.subject.trim() || null,
            bannerImageUrl: draft.bannerImageUrl.trim() || null,
            body: draft.body,
          }),
        t('Notification template created.'),
        true,
      );
    }
  }

  function toggleStatus(template: NotificationTemplateSetting) {
    const action = t(template.isActive ? 'Deactivate' : 'Activate');
    if (!window.confirm(t('{action} {name}?', { action, name: template.code }))) return;
    void run(
      () => changeNotificationTemplateStatus(token, template),
      t(template.isActive ? 'Template deactivated.' : 'Template activated.'),
      false,
    );
  }

  const canSubmit =
    draft.code.trim().length > 0 &&
    draft.body.trim().length > 0 &&
    languageIsAvailable &&
    branchIsAvailable;
  const selectedTemplate = templates.find((template) => template.id === draft.id);

  return (
    <div className="foundation-settings-panel">
      <InlineAlert
        title={t('Provider boundary')}
        message={t(
          'Templates and language/scope rules are configured here. Live WhatsApp, SMS and push delivery still requires provider credentials and approvals.',
        )}
        tone="info"
      />
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}
      {isEditing && !languageIsAvailable && (
        <InlineAlert
          title={t('Disabled template language')}
          message={t('Choose an enabled salon language before saving this template.')}
        />
      )}
      {isEditing && !branchIsAvailable && (
        <InlineAlert
          title={t('Inactive template branch')}
          message={t(
            'Choose an active branch or change the template to salon scope before saving.',
          )}
        />
      )}

      <div className="admin-resource-editor administration-template-panel">
        <div>
          <div className="administration-panel-heading">
            <div>
              <h3>{t('{count} templates', { count: templates.length })}</h3>
              <p>{t('Template directory')}</p>
            </div>
            <ActionButton
              disabled={isSubmitting}
              onClick={() => resetDraft()}
              type="button"
              variant="secondary"
            >
              {t('New template')}
            </ActionButton>
          </div>
          <IndexTable
            ariaLabel={t('Template directory')}
            className="admin-resource-editor__index"
            columns="minmax(220px, 1fr) 90px"
            empty={t('No notification templates configured.')}
            headers={[t('Template'), t('Status')]}
          >
            {templates.map((template) => (
              <IndexRow
                className={draft.id === template.id ? 'is-selected' : ''}
                key={template.id}
                onClick={() => edit(template)}
              >
                <IndexCell>
                  <strong>{template.code}</strong>
                  <small>
                    {template.channel} · {template.languageName} ·{' '}
                    {t(template.scopeType === 'SALON' ? 'Salon' : 'Branch')}
                  </small>
                  <small>
                    {template.body.length > 120 ? `${template.body.slice(0, 120)}…` : template.body}
                  </small>
                </IndexCell>
                <IndexCell>
                  <StatusBadge tone={template.isActive ? 'success' : 'neutral'}>
                    {t(template.isActive ? 'Active' : 'Inactive')}
                  </StatusBadge>
                </IndexCell>
              </IndexRow>
            ))}
          </IndexTable>
        </div>

        <form className="admin-resource-editor__workspace" id="notification-template-editor-workspace" onSubmit={submit}>
          <FormCard
            title={t(isEditing ? 'Edit template' : 'Create template')}
            description={t('Message template, language, channel and scope.')}
          >
            <ImageUploadField
              label={t('Marketing banner')}
              onChange={(bannerImageUrl) => setDraft({ ...draft, bannerImageUrl })}
              purpose="notification"
              token={token}
              value={draft.bannerImageUrl}
            />
            <fieldset disabled={isSubmitting}>
              <div className="administration-form__grid">
                <Field htmlFor="notification-code" label={t('Template code')}>
                  <TextInput
                    id="notification-code"
                    maxLength={100}
                    required
                    value={draft.code}
                    onChange={(event) => setDraft({ ...draft, code: event.target.value })}
                  />
                </Field>
                <Field htmlFor="notification-channel" label={t('Channel')}>
                  <SelectInput
                    id="notification-channel"
                    value={draft.channel}
                    onChange={(event) =>
                      setDraft({
                        ...draft,
                        channel: event.target.value as TemplateDraft['channel'],
                      })
                    }
                  >
                    <option value="WHATSAPP">{t('WhatsApp')}</option>
                    <option value="SMS">{t('SMS')}</option>
                    <option value="PUSH">{t('Push notification')}</option>
                  </SelectInput>
                </Field>
                <Field htmlFor="notification-language" label={t('Language')}>
                  <SelectInput
                    id="notification-language"
                    required
                    value={languageIsAvailable ? (draft.languageId ?? '') : ''}
                    onChange={(event) =>
                      setDraft({
                        ...draft,
                        languageId: event.target.value ? Number(event.target.value) : null,
                      })
                    }
                  >
                    <option value="">{t('Select enabled language')}</option>
                    {languages.map((language) => (
                      <option key={language.id} value={language.id}>
                        {language.name} · {language.nativeName}
                      </option>
                    ))}
                  </SelectInput>
                </Field>
                <Field htmlFor="notification-scope" label={t('Scope')}>
                  <SelectInput
                    id="notification-scope"
                    value={draft.scopeType}
                    onChange={(event) =>
                      setDraft({
                        ...draft,
                        scopeType: event.target.value as 'SALON' | 'BRANCH',
                        branchId: event.target.value === 'SALON' ? null : draft.branchId,
                      })
                    }
                  >
                    <option value="SALON">{t('Salon')}</option>
                    <option value="BRANCH">{t('Branch')}</option>
                  </SelectInput>
                </Field>
                {draft.scopeType === 'BRANCH' && (
                  <Field htmlFor="notification-branch" label={t('Branch')}>
                    <SelectInput
                      id="notification-branch"
                      required
                      value={branchIsAvailable ? (draft.branchId ?? '') : ''}
                      onChange={(event) =>
                        setDraft({
                          ...draft,
                          branchId: event.target.value ? Number(event.target.value) : null,
                        })
                      }
                    >
                      <option value="">{t('Select active branch')}</option>
                      {activeBranches.map((branch) => (
                        <option key={branch.branchId} value={branch.branchId}>
                          {branch.branchName}
                        </option>
                      ))}
                    </SelectInput>
                  </Field>
                )}
              </div>
              <Field
                htmlFor="notification-subject"
                label={t('Subject')}
                optional
                hint={t('Useful for push notifications; SMS and WhatsApp may leave it empty.')}
              >
                <TextInput
                  id="notification-subject"
                  maxLength={250}
                  value={draft.subject}
                  onChange={(event) => setDraft({ ...draft, subject: event.target.value })}
                />
              </Field>
              <Field
                htmlFor="notification-body"
                label={t('Message body')}
                hint={t('Use stable placeholders agreed with the future notification dispatcher.')}
              >
                <TextAreaInput
                  className="textarea-input"
                  id="notification-body"
                  maxLength={10000}
                  required
                  rows={8}
                  value={draft.body}
                  onChange={(event) => setDraft({ ...draft, body: event.target.value })}
                />
              </Field>
            </fieldset>
          </FormCard>

          <SaveBar
            message={t(
              isEditing
                ? 'Save notification template changes.'
                : 'Create the new notification template.',
            )}
            primaryAction={
              <ActionButton disabled={!canSubmit} isLoading={isSubmitting} type="submit">
                {t(isEditing ? 'Save template' : 'Create template')}
              </ActionButton>
            }
            secondaryActions={
              isEditing ? (
                <>
                  <ActionButton onClick={() => resetDraft()} type="button" variant="secondary">
                    {t('Cancel')}
                  </ActionButton>
                  {selectedTemplate && (
                    <ActionButton
                      disabled={isSubmitting}
                      onClick={() => toggleStatus(selectedTemplate)}
                      type="button"
                      variant="ghost"
                    >
                      {t(selectedTemplate.isActive ? 'Deactivate' : 'Activate')}
                    </ActionButton>
                  )}
                </>
              ) : undefined
            }
          />
        </form>
      </div>
    </div>
  );
}

import { type FormEvent, useEffect, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { Button, Field, InlineAlert, TextInput } from '../../shared/ui';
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
  id: string;
  scopeType: 'SALON' | 'BRANCH';
  branchId: string;
  languageId: string;
  code: string;
  channel: 'WHATSAPP' | 'SMS' | 'PUSH';
  subject: string;
  body: string;
  versionNumber: number;
}

const emptyDraft: TemplateDraft = {
  id: '',
  scopeType: 'SALON',
  branchId: '',
  languageId: '',
  code: '',
  channel: 'WHATSAPP',
  subject: '',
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
    languageId: languages[0]?.id ?? '',
  });
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const submitLock = useRef(false);
  const isEditing = draft.id.length > 0;
  const activeBranches = branchSettings.filter((branch) => branch.branchIsActive);

  useEffect(() => {
    if (!draft.id && !languages.some((language) => language.id === draft.languageId)) {
      setDraft((current) => ({ ...current, languageId: languages[0]?.id ?? '' }));
    }
  }, [draft.id, draft.languageId, languages]);

  function reset() {
    setDraft({ ...emptyDraft, languageId: languages[0]?.id ?? '' });
    setError(null);
  }

  function edit(template: NotificationTemplateSetting) {
    setError(null);
    setNotice(null);
    setDraft({
      id: template.id,
      scopeType: template.scopeType,
      branchId: template.branchId ?? '',
      languageId: template.languageId,
      code: template.code,
      channel: template.channel,
      subject: template.subject ?? '',
      body: template.body,
      versionNumber: template.versionNumber,
    });
  }

  async function run(operation: () => Promise<unknown>, message: string) {
    if (submitLock.current) return;
    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);
    setNotice(null);
    try {
      await operation();
      setNotice(message);
      reset();
      onChanged();
    } catch (requestError) {
      setError(requestError instanceof ApiError ? requestError : new ApiError(0, t('Unable to update notification template')));
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (isEditing) {
      const existing = templates.find((template) => template.id === draft.id);
      if (!existing) return;
      void run(
        () => updateNotificationTemplate(token, {
          ...existing,
          scopeType: draft.scopeType,
          branchId: draft.scopeType === 'BRANCH' ? draft.branchId : null,
          languageId: draft.languageId,
          code: draft.code,
          channel: draft.channel,
          subject: draft.subject || null,
          body: draft.body,
          versionNumber: draft.versionNumber,
        }),
        t('Notification template updated.'),
      );
    } else {
      void run(
        () => createNotificationTemplate(token, {
          scopeType: draft.scopeType,
          branchId: draft.scopeType === 'BRANCH' ? draft.branchId : null,
          languageId: draft.languageId,
          code: draft.code,
          channel: draft.channel,
          subject: draft.subject || null,
          body: draft.body,
        }),
        t('Notification template created.'),
      );
    }
  }

  return (
    <div className="foundation-settings-panel">
      <InlineAlert
        title={t('Provider boundary')}
        message={t('Templates and language/scope rules are configured here. Live WhatsApp, SMS and push delivery still requires provider credentials and approvals.')}
        tone="info"
      />
      {error && <InlineAlert title={error.title} message={error.message} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}

      <div className="administration-grid administration-grid--editor">
        <section className="foundation-subcard">
          <div className="administration-card__header">
            <div><span className="eyebrow">{t('Template directory')}</span><h3>{t('{count} templates', { count: templates.length })}</h3></div>
            <Button onClick={reset} type="button" variant="ghost">{t('New template')}</Button>
          </div>
          <div className="administration-list">
            {templates.map((template) => (
              <article className="administration-list-item" key={template.id}>
                <div>
                  <span className={`status-pill ${template.isActive ? 'is-active' : 'is-inactive'}`}>{t(template.isActive ? 'Active' : 'Inactive')}</span>
                  <h3>{template.code}</h3>
                  <p>{template.channel} · {template.languageName} · {t(template.scopeType === 'SALON' ? 'Salon' : 'Branch')}</p>
                  <small>{template.body.length > 120 ? `${template.body.slice(0, 120)}…` : template.body}</small>
                </div>
                <div className="administration-list-item__actions">
                  <Button onClick={() => edit(template)} type="button" variant="secondary">{t('Edit')}</Button>
                  <Button
                    disabled={isSubmitting}
                    onClick={() => void run(
                      () => changeNotificationTemplateStatus(token, template),
                      t(template.isActive ? 'Template deactivated.' : 'Template activated.'),
                    )}
                    type="button"
                    variant="ghost"
                  >
                    {t(template.isActive ? 'Deactivate' : 'Activate')}
                  </Button>
                </div>
              </article>
            ))}
            {templates.length === 0 && <p className="administration-empty">{t('No notification templates configured.')}</p>}
          </div>
        </section>

        <form className="foundation-subcard administration-form" onSubmit={submit}>
          <div className="administration-card__header">
            <div><span className="eyebrow">{t('Message template')}</span><h3>{t(isEditing ? 'Edit template' : 'Create template')}</h3></div>
          </div>
          <div className="administration-form__grid">
            <Field htmlFor="notification-code" label={t('Template code')}>
              <TextInput id="notification-code" maxLength={100} required value={draft.code} onChange={(event) => setDraft({ ...draft, code: event.target.value })} />
            </Field>
            <Field htmlFor="notification-channel" label={t('Channel')}>
              <span className="select-shell">
                <select id="notification-channel" value={draft.channel} onChange={(event) => setDraft({ ...draft, channel: event.target.value as TemplateDraft['channel'] })}>
                  <option value="WHATSAPP">{t('WhatsApp')}</option>
                  <option value="SMS">{t('SMS')}</option>
                  <option value="PUSH">{t('Push notification')}</option>
                </select>
              </span>
            </Field>
            <Field htmlFor="notification-language" label={t('Language')}>
              <span className="select-shell">
                <select id="notification-language" required value={draft.languageId} onChange={(event) => setDraft({ ...draft, languageId: event.target.value })}>
                  <option value="">{t('Select enabled language')}</option>
                  {languages.map((language) => <option key={language.id} value={language.id}>{language.name} · {language.nativeName}</option>)}
                </select>
              </span>
            </Field>
            <Field htmlFor="notification-scope" label={t('Scope')}>
              <span className="select-shell">
                <select id="notification-scope" value={draft.scopeType} onChange={(event) => setDraft({ ...draft, scopeType: event.target.value as 'SALON' | 'BRANCH', branchId: event.target.value === 'SALON' ? '' : draft.branchId })}>
                  <option value="SALON">{t('Salon')}</option>
                  <option value="BRANCH">{t('Branch')}</option>
                </select>
              </span>
            </Field>
            {draft.scopeType === 'BRANCH' && (
              <Field htmlFor="notification-branch" label={t('Branch')}>
                <span className="select-shell">
                  <select id="notification-branch" required value={draft.branchId} onChange={(event) => setDraft({ ...draft, branchId: event.target.value })}>
                    <option value="">{t('Select active branch')}</option>
                    {activeBranches.map((branch) => <option key={branch.branchId} value={branch.branchId}>{branch.branchName}</option>)}
                  </select>
                </span>
              </Field>
            )}
          </div>
          <Field htmlFor="notification-subject" label={t('Subject')} optional hint={t('Useful for push notifications; SMS and WhatsApp may leave it empty.')}>
            <TextInput id="notification-subject" maxLength={250} value={draft.subject} onChange={(event) => setDraft({ ...draft, subject: event.target.value })} />
          </Field>
          <Field htmlFor="notification-body" label={t('Message body')} hint={t('Use stable placeholders agreed with the future notification dispatcher.')}>
            <textarea className="textarea-input" id="notification-body" maxLength={10000} required rows={8} value={draft.body} onChange={(event) => setDraft({ ...draft, body: event.target.value })} />
          </Field>
          <div className="administration-form__actions">
            {isEditing && <Button onClick={reset} type="button" variant="ghost">{t('Cancel')}</Button>}
            <Button disabled={!draft.languageId || (draft.scopeType === 'BRANCH' && !draft.branchId)} isLoading={isSubmitting} type="submit">{t(isEditing ? 'Save template' : 'Create template')}</Button>
          </div>
        </form>
      </div>
    </div>
  );
}

import { type FormEvent, useEffect, useMemo, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { FormCard, SaveBar, StatusBadge } from '../../shared/AdminSystem';
import { ActionButton, InlineAlert, InputControl } from '../../shared/ui';
import { getAdministrationModules, updateAdministrationModules } from './administrationApi';
import type { AdministrationModule } from './administrationTypes';

export function ModuleAdministrationPanel({ token }: { token: string }) {
  const { t } = useLocale();
  const [modules, setModules] = useState<AdministrationModule[]>([]);
  const [baseline, setBaseline] = useState<AdministrationModule[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  useEffect(() => {
    let mounted = true;
    setIsLoading(true);
    setError(null);
    getAdministrationModules(token)
      .then((result) => {
        if (!mounted) return;
        setModules(result);
        setBaseline(result);
      })
      .catch((requestError: unknown) => {
        if (!mounted) return;
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, t('Unable to load modules')),
        );
      })
      .finally(() => {
        if (mounted) setIsLoading(false);
      });
    return () => {
      mounted = false;
    };
  }, [t, token]);

  const enabledCodes = useMemo(
    () => new Set(modules.filter((module) => module.isEnabled).map((module) => module.code)),
    [modules],
  );
  const dependencyError = modules.find(
    (module) =>
      module.isEnabled &&
      module.requiredModuleCodes.some((requiredCode) => !enabledCodes.has(requiredCode)),
  );
  const unavailableEnabledModule = modules.find(
    (module) => module.isEnabled && !module.isAllowed,
  );
  const isDirty = modules.some((module) => {
    const original = baseline.find((item) => item.id === module.id);
    return original?.isEnabled !== module.isEnabled;
  });
  const canSave = isDirty && !dependencyError && !unavailableEnabledModule && !isSaving;

  function toggleModule(id: number, isEnabled: boolean) {
    setNotice(null);
    setModules((current) =>
      current.map((module) => (module.id === id ? { ...module, isEnabled } : module)),
    );
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!canSave) return;
    setIsSaving(true);
    setError(null);
    setNotice(null);
    try {
      const result = await updateAdministrationModules(token, modules);
      setModules(result);
      setBaseline(result);
      setNotice(t('Modules updated. Sign in again to refresh feature access.'));
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to update modules')),
      );
    } finally {
      setIsSaving(false);
    }
  }

  return (
    <form className="settings-stack administration-settings-panel" onSubmit={submit}>
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Saved')} message={notice} tone="success" />}
      {dependencyError && (
        <InlineAlert
          title={t('Module dependency required')}
          message={t('{module} requires {dependencies}.', {
            module: dependencyError.name,
            dependencies: dependencyError.requiredModuleCodes
              .filter((code) => !enabledCodes.has(code))
              .join(', '),
          })}
        />
      )}
      {unavailableEnabledModule && (
        <InlineAlert
          title={t('Module entitlement unavailable')}
          message={t('Disable {module} before saving because it is not currently entitled.', {
            module: unavailableEnabledModule.name,
          })}
        />
      )}

      <FormCard
        title={t('Modules')}
        description={t('Enable only the salon features that are licensed and needed for daily operations.')}
      >
        {isLoading ? (
          <p>{t('Loading modules...')}</p>
        ) : (
          <div className="administration-check-grid">
            {modules.map((module) => (
              <label className="administration-check" key={module.id}>
                <InputControl
                  checked={module.isEnabled}
                  disabled={
                    isSaving || module.isCore || (!module.isAllowed && !module.isEnabled)
                  }
                  onChange={(event) => toggleModule(module.id, event.target.checked)}
                  type="checkbox"
                />
                <span>
                  <strong>{t(module.name)}</strong>
                  <small>{t(module.description ?? module.code)}</small>
                  {module.requiredModuleCodes.length > 0 && (
                    <small>
                      {t('Requires')}: {module.requiredModuleCodes.join(', ')}
                    </small>
                  )}
                </span>
                <StatusBadge
                  tone={module.isCore || module.isEnabled ? 'success' : module.isAllowed ? 'neutral' : 'warning'}
                >
                  {t(
                    module.isCore
                      ? 'Core'
                      : !module.isAllowed
                        ? 'Not entitled'
                        : module.isEnabled
                          ? 'Enabled'
                          : 'Disabled',
                  )}
                </StatusBadge>
              </label>
            ))}
          </div>
        )}
      </FormCard>

      <SaveBar
        message={t('Module changes affect feature permissions after the next sign-in.')}
        primaryAction={
          <ActionButton disabled={!canSave} isLoading={isSaving} type="submit">
            {t('Save modules')}
          </ActionButton>
        }
        secondaryActions={
          isDirty ? (
            <ActionButton
              disabled={isSaving}
              onClick={() => {
                setModules(baseline);
                setError(null);
                setNotice(null);
              }}
              type="button"
              variant="secondary"
            >
              {t('Reset')}
            </ActionButton>
          ) : undefined
        }
      />
    </form>
  );
}

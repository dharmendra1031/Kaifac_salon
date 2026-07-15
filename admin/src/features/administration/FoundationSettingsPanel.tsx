import { useEffect, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { Button, InlineAlert } from '../../shared/ui';
import { BranchOverrideSettingsPanel } from './BranchOverrideSettingsPanel';
import { getFoundationSettingsOverview } from './foundationSettingsApi';
import type { FoundationSettingsOverview } from './foundationSettingsTypes';
import { NotificationTemplateSettingsPanel } from './NotificationTemplateSettingsPanel';
import { TaxSettingsPanel } from './TaxSettingsPanel';
import type { AdministrationLanguage } from './administrationTypes';
import './foundation-settings.css';

type FoundationTab = 'branch' | 'tax' | 'notifications';

interface FoundationSettingsPanelProps {
  token: string;
  languages: AdministrationLanguage[];
  refreshSignal?: number;
}

export function FoundationSettingsPanel({
  token,
  languages,
  refreshSignal = 0,
}: FoundationSettingsPanelProps) {
  const { t } = useLocale();
  const [tab, setTab] = useState<FoundationTab>('branch');
  const [overview, setOverview] = useState<FoundationSettingsOverview | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    let active = true;
    setIsLoading(true);
    setError(null);
    getFoundationSettingsOverview(token)
      .then((result) => {
        if (!active) return;
        setOverview(result);
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setOverview(null);
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, t('Unable to load foundation settings')),
        );
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });

    return () => {
      active = false;
    };
  }, [languages, refreshKey, refreshSignal, t, token]);

  return (
    <section className="administration-card">
      <div className="administration-card__header">
        <div>
          <span className="eyebrow">{t('Advanced foundation')}</span>
          <h2>{t('Branch overrides, tax and notification templates')}</h2>
          <p>{t('These records prepare later operational modules without enabling unfinished transactions.')}</p>
        </div>
        <Button
          disabled={isLoading}
          onClick={() => setRefreshKey((value) => value + 1)}
          type="button"
          variant="secondary"
        >
          {t('Refresh foundation')}
        </Button>
      </div>

      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}

      <nav className="foundation-settings-tabs" aria-label={t('Advanced foundation')}>
        <button className={tab === 'branch' ? 'is-active' : ''} onClick={() => setTab('branch')} type="button">{t('Branch overrides')}</button>
        <button className={tab === 'tax' ? 'is-active' : ''} onClick={() => setTab('tax')} type="button">{t('Tax structure')}</button>
        <button className={tab === 'notifications' ? 'is-active' : ''} onClick={() => setTab('notifications')} type="button">{t('Notification templates')}</button>
      </nav>

      {isLoading && !overview && <p className="administration-empty">{t('Loading foundation settings…')}</p>}
      {overview && tab === 'branch' && (
        <BranchOverrideSettingsPanel
          settings={overview.branchSettings}
          token={token}
          onChanged={() => setRefreshKey((value) => value + 1)}
        />
      )}
      {overview && tab === 'tax' && (
        <TaxSettingsPanel
          branchSettings={overview.branchSettings}
          schemes={overview.taxSchemes}
          token={token}
          onChanged={() => setRefreshKey((value) => value + 1)}
        />
      )}
      {overview && tab === 'notifications' && (
        <NotificationTemplateSettingsPanel
          branchSettings={overview.branchSettings}
          languages={languages.filter((language) => language.isEnabled)}
          templates={overview.notificationTemplates}
          token={token}
          onChanged={() => setRefreshKey((value) => value + 1)}
        />
      )}
    </section>
  );
}

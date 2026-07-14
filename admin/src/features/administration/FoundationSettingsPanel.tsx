import { useEffect, useState } from 'react';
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
}

export function FoundationSettingsPanel({ token, languages }: FoundationSettingsPanelProps) {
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
        if (active) setOverview(result);
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, 'Unable to load foundation settings'),
        );
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });

    return () => {
      active = false;
    };
  }, [refreshKey, token]);

  return (
    <section className="administration-card">
      <div className="administration-card__header">
        <div>
          <span className="eyebrow">Advanced foundation</span>
          <h2>Branch overrides, tax and notification templates</h2>
          <p>These records prepare later operational modules without enabling unfinished transactions.</p>
        </div>
        <Button
          disabled={isLoading}
          onClick={() => setRefreshKey((value) => value + 1)}
          type="button"
          variant="secondary"
        >
          Refresh foundation
        </Button>
      </div>

      {error && <InlineAlert title={error.title} message={error.message} />}

      <nav className="foundation-settings-tabs" aria-label="Advanced settings sections">
        <button className={tab === 'branch' ? 'is-active' : ''} onClick={() => setTab('branch')} type="button">Branch overrides</button>
        <button className={tab === 'tax' ? 'is-active' : ''} onClick={() => setTab('tax')} type="button">Tax structure</button>
        <button className={tab === 'notifications' ? 'is-active' : ''} onClick={() => setTab('notifications')} type="button">Notification templates</button>
      </nav>

      {isLoading && !overview && <p className="administration-empty">Loading foundation settings…</p>}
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

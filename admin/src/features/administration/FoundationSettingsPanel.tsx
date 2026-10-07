import { useEffect, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { FormCard, PageTabs } from '../../shared/AdminSystem';
import { InlineAlert, ActionButton } from '../../shared/ui';
import { BranchOverrideSettingsPanel } from './BranchOverrideSettingsPanel';
import { BranchFeatureSettingsPanel } from './BranchFeatureSettingsPanel';
import { BookingPolicySettingsPanel } from './BookingPolicySettingsPanel';
import { CustomerSignupSettingsPanel } from './CustomerSignupSettingsPanel';
import { getFoundationSettingsOverview } from './foundationSettingsApi';
import type { FoundationSettingsOverview } from './foundationSettingsTypes';
import { NotificationTemplateSettingsPanel } from './NotificationTemplateSettingsPanel';
import { TaxSettingsPanel } from './TaxSettingsPanel';
import type { AdministrationLanguage } from './administrationTypes';

type FoundationTab = 'branch' | 'features' | 'booking' | 'signup' | 'tax' | 'notifications';

interface FoundationSettingsPanelProps {
  token: string;
  currentBranchId: number;
  languages: AdministrationLanguage[];
  permissions: ReadonlySet<string>;
  refreshSignal?: number;
}

function currentBranchFirst<T extends { branchId: number }>(items: T[], branchId: number): T[] {
  return [...items].sort(
    (left, right) => Number(right.branchId === branchId) - Number(left.branchId === branchId),
  );
}

export function FoundationSettingsPanel({
  token,
  currentBranchId,
  languages,
  permissions,
  refreshSignal = 0,
}: FoundationSettingsPanelProps) {
  const { t } = useLocale();
  const canManageTax = permissions.has('settings.tax.manage');
  const canManageNotifications = permissions.has('marketing.manage');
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
    <FormCard
      title={t('Advanced foundation')}
      description={t(
        'These records prepare later operational modules without enabling unfinished transactions.',
      )}
    >
      <div className="administration-panel-heading administration-panel-heading--compact">
        <span />
        <ActionButton
          disabled={isLoading}
          onClick={() => setRefreshKey((value) => value + 1)}
          type="button"
          variant="secondary"
        >
          {t('Refresh foundation')}
        </ActionButton>
      </div>

      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}

      <PageTabs label={t('Advanced foundation')}>
        <ActionButton
          aria-selected={tab === 'branch'}
          className={tab === 'branch' ? 'is-active' : ''}
          onClick={() => setTab('branch')}
          type="button"
        >
          {t('Branch overrides')}
        </ActionButton>
        <ActionButton
          aria-selected={tab === 'features'}
          className={tab === 'features' ? 'is-active' : ''}
          onClick={() => setTab('features')}
          type="button"
        >
          {t('Branch features')}
        </ActionButton>
        <ActionButton
          aria-selected={tab === 'booking'}
          className={tab === 'booking' ? 'is-active' : ''}
          onClick={() => setTab('booking')}
          type="button"
        >
          {t('Online booking')}
        </ActionButton>
        <ActionButton
          aria-selected={tab === 'signup'}
          className={tab === 'signup' ? 'is-active' : ''}
          onClick={() => setTab('signup')}
          type="button"
        >
          {t('Customer signup')}
        </ActionButton>
        {canManageTax && (
          <ActionButton
            aria-selected={tab === 'tax'}
            className={tab === 'tax' ? 'is-active' : ''}
            onClick={() => setTab('tax')}
            type="button"
          >
            {t('Tax structure')}
          </ActionButton>
        )}
        {canManageNotifications && (
          <ActionButton
            aria-selected={tab === 'notifications'}
            className={tab === 'notifications' ? 'is-active' : ''}
            onClick={() => setTab('notifications')}
            type="button"
          >
            {t('Notification templates')}
          </ActionButton>
        )}
      </PageTabs>

      {isLoading && !overview && (
        <p className="administration-empty">{t('Loading foundation settings…')}</p>
      )}
      {overview && tab === 'branch' && (
        <BranchOverrideSettingsPanel
          settings={currentBranchFirst(overview.branchSettings, currentBranchId)}
          token={token}
          onChanged={() => setRefreshKey((value) => value + 1)}
        />
      )}
      {overview && tab === 'booking' && (
        <BookingPolicySettingsPanel
          policies={currentBranchFirst(overview.bookingPolicies, currentBranchId)}
          token={token}
          onChanged={() => setRefreshKey((value) => value + 1)}
        />
      )}
      {overview && tab === 'features' && (
        <BranchFeatureSettingsPanel
          features={currentBranchFirst(overview.branchFeatures, currentBranchId)}
          token={token}
          onChanged={() => setRefreshKey((value) => value + 1)}
        />
      )}
      {overview && tab === 'signup' && <CustomerSignupSettingsPanel token={token} />}
      {overview && tab === 'tax' && canManageTax && (
        <TaxSettingsPanel
          branchSettings={overview.branchSettings}
          schemes={overview.taxSchemes}
          token={token}
          onChanged={() => setRefreshKey((value) => value + 1)}
        />
      )}
      {overview && tab === 'notifications' && canManageNotifications && (
        <NotificationTemplateSettingsPanel
          branchSettings={overview.branchSettings}
          languages={languages.filter((language) => language.isEnabled)}
          templates={overview.notificationTemplates}
          token={token}
          onChanged={() => setRefreshKey((value) => value + 1)}
        />
      )}
    </FormCard>
  );
}

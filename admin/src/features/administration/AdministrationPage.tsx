import { useEffect, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { Button, Icon, InlineAlert, PageLoader } from '../../shared/ui';
import { getAdministrationOverview } from './administrationApi';
import { BranchAdministrationPanel } from './BranchAdministrationPanel';
import { RoleAdministrationPanel } from './RoleAdministrationPanel';
import { SettingsAdministrationPanel } from './SettingsAdministrationPanel';
import { UserAdministrationPanel } from './UserAdministrationPanel';
import type { AdministrationOverview } from './administrationTypes';
import './administration.css';
import './administration-tokens.css';

type AdministrationTab = 'users' | 'roles' | 'branches' | 'settings';

const tabs: Array<{ id: AdministrationTab; label: string; icon: 'user' | 'shield' | 'branch' | 'settings' }> = [
  { id: 'users', label: 'Users', icon: 'user' },
  { id: 'roles', label: 'Roles & permissions', icon: 'shield' },
  { id: 'branches', label: 'Branches', icon: 'branch' },
  { id: 'settings', label: 'Salon settings', icon: 'settings' },
];

export function AdministrationPage() {
  const { session } = useAuth();
  const { t } = useLocale();
  const token = session?.accessToken;
  const [tab, setTab] = useState<AdministrationTab>('users');
  const [overview, setOverview] = useState<AdministrationOverview | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    let active = true;
    if (!token) {
      setOverview(null);
      setError(null);
      setIsLoading(false);
      return () => {
        active = false;
      };
    }

    setIsLoading(true);
    setError(null);
    getAdministrationOverview(token)
      .then((result) => {
        if (active) setOverview(result);
      })
      .catch((requestError: unknown) => {
        if (!active) return;
        setOverview(null);
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, t('Unable to load administration console')),
        );
      })
      .finally(() => {
        if (active) setIsLoading(false);
      });

    return () => {
      active = false;
    };
  }, [refreshKey, t, token]);

  if (!token) return null;
  if (isLoading && !overview) return <PageLoader label={t('Loading secure administration controls')} />;

  return (
    <section className="administration-page">
      <header className="administration-hero">
        <div>
          <span className="eyebrow">{t('Phase 1 control center')}</span>
          <h1>{t('Users, access, branches and settings')}</h1>
          <p>{t('Manage salon-level security and configuration. Every write is permission checked, branch aware, audited and protected by optimistic concurrency.')}</p>
        </div>
        <Button
          disabled={isLoading}
          leadingIcon="arrow"
          onClick={() => setRefreshKey((value) => value + 1)}
          variant="secondary"
        >
          {t('Refresh')}
        </Button>
      </header>

      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}

      <nav className="administration-tabs" aria-label={t('Administration sections')}>
        {tabs.map((item) => (
          <button
            aria-current={tab === item.id ? 'page' : undefined}
            className={tab === item.id ? 'is-active' : ''}
            key={item.id}
            onClick={() => setTab(item.id)}
            type="button"
          >
            <Icon name={item.icon} size={18} />
            <span>{t(item.label)}</span>
          </button>
        ))}
      </nav>

      {overview && (
        <div className="administration-content" aria-busy={isLoading}>
          {tab === 'users' && (
            <UserAdministrationPanel
              branches={overview.branches}
              roles={overview.roles}
              token={token}
              users={overview.users}
              onChanged={() => setRefreshKey((value) => value + 1)}
            />
          )}
          {tab === 'roles' && (
            <RoleAdministrationPanel
              permissions={overview.permissions}
              roles={overview.roles}
              token={token}
              onChanged={() => setRefreshKey((value) => value + 1)}
            />
          )}
          {tab === 'branches' && (
            <BranchAdministrationPanel
              branches={overview.branches}
              token={token}
              onChanged={() => setRefreshKey((value) => value + 1)}
            />
          )}
          {tab === 'settings' && (
            <SettingsAdministrationPanel
              languages={overview.languages}
              paymentMethods={overview.paymentMethods}
              settings={overview.salonSettings}
              token={token}
              onChanged={() => setRefreshKey((value) => value + 1)}
            />
          )}
        </div>
      )}
    </section>
  );
}

import { useEffect, useMemo, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { AdminPage, PageTabs } from '../../shared/AdminSystem';
import { Icon, InlineAlert, PageLoader, ActionButton } from '../../shared/ui';
import { getAdministrationOverview } from './administrationApi';
import { BranchAdministrationPanel } from './BranchAdministrationPanel';
import { ModuleAdministrationPanel } from './ModuleAdministrationPanel';
import { RoleAdministrationPanel } from './RoleAdministrationPanel';
import { SettingsAdministrationPanel } from './SettingsAdministrationPanel';
import { UserAdministrationPanel } from './UserAdministrationPanel';
import type { AdministrationOverview } from './administrationTypes';

type AdministrationTab = 'users' | 'roles' | 'branches' | 'modules' | 'settings';

const tabs: Array<{
  id: AdministrationTab;
  label: string;
  icon: 'user' | 'shield' | 'branch' | 'settings';
  permissions: readonly string[];
}> = [
  { id: 'users', label: 'Users', icon: 'user', permissions: ['users.view'] },
  {
    id: 'branches',
    label: 'Branches',
    icon: 'branch',
    permissions: ['branches.view', 'branches.manage'],
  },
  { id: 'roles', label: 'Roles & permissions', icon: 'shield', permissions: ['roles.manage'] },
  {
    id: 'modules',
    label: 'Modules',
    icon: 'settings',
    permissions: ['settings.modules.manage'],
  },
  {
    id: 'settings',
    label: 'Salon settings',
    icon: 'settings',
    permissions: [
      'settings.currency.manage',
      'settings.tax.manage',
      'settings.payments.manage',
      'settings.languages.manage',
      'settings.branch.manage',
      'marketing.manage',
    ],
  },
];

export function AdministrationPage() {
  const { session } = useAuth();
  const { t } = useLocale();
  const token = session?.accessToken;
  const grantedPermissions = useMemo(
    () => new Set(session?.user.permissions ?? []),
    [session?.user.permissions],
  );
  const availableTabs = useMemo(
    () =>
      tabs.filter((item) =>
        item.permissions.some((permission) => grantedPermissions.has(permission)),
      ),
    [grantedPermissions],
  );
  const needsOverview = availableTabs.some((item) => item.id !== 'modules');
  const [tab, setTab] = useState<AdministrationTab>('users');
  const [overview, setOverview] = useState<AdministrationOverview | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [isLoading, setIsLoading] = useState(needsOverview);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    if (availableTabs.some((item) => item.id === tab)) return;
    const firstAvailable = availableTabs[0];
    if (firstAvailable) setTab(firstAvailable.id);
  }, [availableTabs, tab]);

  useEffect(() => {
    let active = true;
    if (!token || !needsOverview) {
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
  }, [needsOverview, refreshKey, t, token]);

  if (!token) return null;
  if (isLoading && !overview)
    return <PageLoader label={t('Loading secure administration controls')} />;

  const activeTab = availableTabs.find((item) => item.id === tab) ?? availableTabs[0];
  const canManageBranches =
    grantedPermissions.has('branches.view') && grantedPermissions.has('branches.manage');
  const canManageUsers =
    grantedPermissions.has('users.view') && grantedPermissions.has('users.manage');

  return (
    <AdminPage
      badge={t(activeTab?.label ?? 'Administration')}
      breadcrumbs={[t('Management')]}
      className="administration-page"
      secondaryActions={
        needsOverview ? (
          <ActionButton
            disabled={isLoading}
            leadingIcon="arrow"
            onClick={() => setRefreshKey((value) => value + 1)}
            variant="secondary"
          >
            {t('Refresh')}
          </ActionButton>
        ) : undefined
      }
      subtitle={t('Manage only the salon administration areas granted to your active role.')}
      title={t('Branches, users, access and settings')}
    >
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}

      {availableTabs.length > 0 && (
        <PageTabs label={t('Administration sections')}>
          {availableTabs.map((item) => (
            <ActionButton
              aria-selected={tab === item.id}
              className={tab === item.id ? 'is-active' : ''}
              key={item.id}
              onClick={() => setTab(item.id)}
              type="button"
            >
              <Icon name={item.icon} size={18} />
              <span>{t(item.label)}</span>
            </ActionButton>
          ))}
        </PageTabs>
      )}

      {activeTab?.id === 'modules' && <ModuleAdministrationPanel token={token} />}

      {overview && activeTab && activeTab.id !== 'modules' && (
        <div className="administration-content" aria-busy={isLoading}>
          {activeTab.id === 'users' && (
            <UserAdministrationPanel
              branches={overview.branches}
              canManage={canManageUsers}
              employees={overview.employees}
              roles={overview.roles}
              token={token}
              users={overview.users}
              phoneRules={overview}
              onChanged={() => setRefreshKey((value) => value + 1)}
            />
          )}
          {activeTab.id === 'roles' && (
            <RoleAdministrationPanel
              permissions={overview.permissions}
              roles={overview.roles}
              token={token}
              onChanged={() => setRefreshKey((value) => value + 1)}
            />
          )}
          {activeTab.id === 'branches' && (
            <BranchAdministrationPanel
              branches={overview.branches}
              canManage={canManageBranches}
              phoneRules={overview}
              token={token}
              onChanged={() => setRefreshKey((value) => value + 1)}
            />
          )}
          {activeTab.id === 'settings' && (
            <SettingsAdministrationPanel
              currentBranchId={session?.user.currentBranchId ?? session?.user.defaultBranchId ?? 0}
              languages={overview.languages}
              paymentMethods={overview.paymentMethods}
              permissions={grantedPermissions}
              settings={overview.salonSettings}
              token={token}
              onChanged={() => setRefreshKey((value) => value + 1)}
            />
          )}
        </div>
      )}
    </AdminPage>
  );
}

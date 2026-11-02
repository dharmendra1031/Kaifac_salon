import { useEffect, useMemo, useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router';
import { administrationConsolePermissions } from '../core/permissions';
import { AdminTopBar } from '../shared/AdminSystem';
import { Icon, type IconName, ActionButton, SelectInput } from '../shared/ui';
import { useAuth } from './AuthProvider';
import { LanguageSelect, useLocale } from './LocaleProvider';

interface NavigationItem {
  label: string;
  icon: IconName;
  path: string;
  requiredPermission?: string;
  requiredPermissions?: readonly string[];
  anyPermissions?: readonly string[];
}

interface NavigationSection {
  label: string;
  items: NavigationItem[];
}

const navigationSections: NavigationSection[] = [
  {
    label: 'Workspace',
    items: [
      { label: 'Dashboard', icon: 'dashboard', path: '/dashboard' },
      { label: 'Employee Performance', icon: 'user', path: '/employee-performance', requiredPermission: 'reports.view' },
      {
        label: 'Services',
        icon: 'services',
        path: '/services',
        requiredPermission: 'services.view',
      },
      {
        label: 'Customers',
        icon: 'customers',
        path: '/customers',
        requiredPermission: 'customers.view',
      },
      {
        label: 'Employees',
        icon: 'user',
        path: '/employees',
        requiredPermission: 'employees.view',
      },
      {
        label: 'Attendance',
        icon: 'calendar',
        path: '/attendance',
        requiredPermission: 'attendance.view',
      },
      {
        label: 'Inventory',
        icon: 'branch',
        path: '/inventory',
        anyPermissions: ['inventory.view', 'purchase.view', 'products.view'],
      },
      {
        label: 'Appointments',
        icon: 'calendar',
        path: '/appointments',
        requiredPermission: 'appointments.view',
      },
      { label: 'Reports', icon: 'reports', path: '/reports', requiredPermission: 'reports.view' },
      {
        label: 'Administration',
        icon: 'branch',
        path: '/administration',
        anyPermissions: administrationConsolePermissions,
      },
    ],
  },
  {
    label: 'Growth',
    items: [
      {
        label: 'Membership Plans',
        icon: 'customers',
        path: '/membership-plans',
        requiredPermission: 'membership.view',
      },
      {
        label: 'Subscriptions',
        icon: 'customers',
        path: '/membership-subscriptions',
        requiredPermission: 'membership.view',
      },
      { label: 'Loyalty', icon: 'sparkles', path: '/loyalty', requiredPermission: 'loyalty.view' },
    ],
  },
  {
    label: 'Finance',
    items: [
      {
        label: 'Commissions',
        icon: 'reports',
        path: '/commissions',
        requiredPermission: 'commission.view',
      },
      { label: 'Payroll', icon: 'reports', path: '/payroll', requiredPermission: 'payroll.view' },
    ],
  },
  {
    label: 'Stock',
    items: [
      {
        label: 'Products',
        icon: 'services',
        path: '/products',
        requiredPermission: 'products.view',
      },
      {
        label: 'Packages',
        icon: 'branch',
        path: '/service-packages',
        requiredPermission: 'packages.view',
      },
      {
        label: 'Branch Service Prices',
        icon: 'services',
        path: '/branch-service-prices',
        requiredPermission: 'services.view',
      },
    ],
  },
];

export function AdminShell() {
  const navigate = useNavigate();
  const location = useLocation();
  const { session, signOut, switchBranch } = useAuth();
  const { t } = useLocale();
  const [isSidebarOpen, setIsSidebarOpen] = useState(false);
  const [isSwitchingBranch, setIsSwitchingBranch] = useState(false);
  const [searchQuery, setSearchQuery] = useState('');
  const [searchMessage, setSearchMessage] = useState('');
  const user = session?.user;
  const accessibleBranches = user?.branches ?? [];
  const currentBranchId = user?.currentBranchId ?? user?.defaultBranchId ?? 0;
  const currentBranch = accessibleBranches.find((branch) => branch.branchId === currentBranchId);

  useEffect(() => {
    if (!isSidebarOpen) return;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setIsSidebarOpen(false);
    };
    window.addEventListener('keydown', handleKeyDown);
    return () => {
      document.body.style.overflow = previousOverflow;
      window.removeEventListener('keydown', handleKeyDown);
    };
  }, [isSidebarOpen]);

  useEffect(() => {
    const focusSearch = (event: KeyboardEvent) => {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault();
        document.querySelector<HTMLInputElement>('[data-admin-search]')?.focus();
      }
    };
    window.addEventListener('keydown', focusSearch);
    return () => window.removeEventListener('keydown', focusSearch);
  }, []);

  const visibleNavigationSections = useMemo(() => {
    if (!user) return [];
    const permissions = new Set(user.permissions);
    return navigationSections
      .map((section) => ({
        ...section,
        items: section.items.filter((item) => {
          if (item.requiredPermission && !permissions.has(item.requiredPermission)) return false;
          if (
            item.requiredPermissions &&
            !item.requiredPermissions.every((permission) => permissions.has(permission))
          )
            return false;
          if (
            item.anyPermissions &&
            !item.anyPermissions.some((permission) => permissions.has(permission))
          )
            return false;
          return true;
        }),
      }))
      .filter((section) => section.items.length > 0);
  }, [user]);

  const searchableItems = useMemo(
    () => visibleNavigationSections.flatMap((section) => section.items),
    [visibleNavigationSections],
  );
  const activeNavigationLabel =
    searchableItems.find((item) => location.pathname.startsWith(item.path))?.label ?? 'Dashboard';

  if (!user) return null;

  function handleSignOut() {
    setIsSidebarOpen(false);
    signOut();
    navigate('/login', { replace: true });
  }

  async function handleBranchChange(rawBranchId: string) {
    const branchId = Number(rawBranchId);
    if (
      !Number.isSafeInteger(branchId) ||
      branchId <= 0 ||
      branchId === currentBranchId ||
      isSwitchingBranch
    )
      return;

    const targetBranch = accessibleBranches.find((branch) => branch.branchId === branchId);
    const targetName = targetBranch?.name ?? t('selected branch');
    const confirmed = window.confirm(
      `${t('Switch branch')} — ${targetName}\n\n${t(
        'Switching branch reloads branch-scoped data. Save any changes on this screen first; unsaved changes will be discarded.',
      )}`,
    );
    if (!confirmed) return;

    setIsSwitchingBranch(true);
    try {
      await switchBranch(branchId);
      setSearchQuery('');
      setIsSidebarOpen(false);
    } catch (error) {
      const message = error instanceof Error ? error.message : t('Unable to switch branch.');
      window.alert(t(message));
    } finally {
      setIsSwitchingBranch(false);
    }
  }

  function submitAdminSearch() {
    const normalized = searchQuery.trim().toLocaleLowerCase();
    if (!normalized) return;
    const match = searchableItems.find(
      (item) =>
        t(item.label).toLocaleLowerCase().includes(normalized) ||
        item.label.toLocaleLowerCase().includes(normalized),
    );
    if (!match) {
      setSearchMessage(t('No matching page found. Try another page name.'));
      return;
    }
    setSearchMessage('');
    setSearchQuery('');
    navigate(match.path);
  }

  return (
    <div className="dashboard-shell">
      <ActionButton
        aria-hidden={!isSidebarOpen}
        aria-label={t('Close navigation')}
        className={`sidebar-backdrop ${isSidebarOpen ? 'is-visible' : ''}`}
        onClick={() => setIsSidebarOpen(false)}
        tabIndex={isSidebarOpen ? 0 : -1}
        type="button"
      />

      <aside
        aria-label={t('Workspace navigation')}
        aria-modal={isSidebarOpen ? true : undefined}
        className={`sidebar ${isSidebarOpen ? 'is-open' : ''}`}
        id="dashboard-navigation"
      >
        <div className="sidebar__header">
          <div className="figma-admin-brand" data-salon-brand>
            <img alt="" data-brand-logo hidden />
            <span className="figma-admin-brand__text">
              <strong data-brand-name>Salon</strong>
              <small>{t('Salon Admin')}</small>
            </span>
          </div>
          <ActionButton
            aria-label={t('Close menu')}
            className="icon-button sidebar__close"
            onClick={() => setIsSidebarOpen(false)}
            type="button"
          >
            <Icon name="close" size={20} />
          </ActionButton>
        </div>

        <div className="sidebar__workspace sidebar__workspace--selector">
          <span className="sidebar__workspace-icon">
            <Icon name="building" size={18} />
          </span>
          <label className="sidebar__branch-selector">
            <small>{t('Current branch')}</small>
            <SelectInput
              aria-label={t('Current branch')}
              dir="auto"
              disabled={isSwitchingBranch || accessibleBranches.length <= 1}
              onChange={(event) => void handleBranchChange(event.target.value)}
              title={
                currentBranch
                  ? `${currentBranch.name} · ${currentBranch.code}`
                  : t('Current branch')
              }
              value={currentBranchId || ''}
            >
              {accessibleBranches.map((branch) => (
                <option key={branch.branchId} value={branch.branchId}>
                  {branch.name} · {branch.code}
                </option>
              ))}
            </SelectInput>
            {currentBranch && (
              <span className="sidebar__branch-full-name" dir="auto">
                {currentBranch.name} · {currentBranch.code}
              </span>
            )}
          </label>
          <span
            className={`status-dot ${isSwitchingBranch ? 'is-loading' : ''}`}
            title={t(isSwitchingBranch ? 'Switching branch' : 'Connected')}
          />
        </div>

        <nav className="sidebar__nav" aria-label={t('Workspace')}>
          {visibleNavigationSections.map((section) => (
            <details className="sidebar__section" key={section.label} open>
              <summary className="sidebar__label">
                <span>{t(section.label)}</span>
                <span aria-hidden="true" className="sidebar__section-chevron">
                  ⌄
                </span>
              </summary>
              <div className="sidebar__section-links">
                {section.items.map((item) => (
                  <NavLink
                    className={({ isActive }) => `sidebar-link ${isActive ? 'is-active' : ''}`}
                    key={item.label}
                    onClick={() => setIsSidebarOpen(false)}
                    to={item.path}
                  >
                    <Icon name={item.icon} size={19} />
                    <span>{t(item.label)}</span>
                  </NavLink>
                ))}
              </div>
            </details>
          ))}
        </nav>
      </aside>

      <AdminTopBar
        leading={
          <>
            <ActionButton
              aria-controls="dashboard-navigation"
              aria-expanded={isSidebarOpen}
              aria-label={t('Open navigation')}
              className="icon-button dashboard-mobile-menu"
              onClick={() => setIsSidebarOpen(true)}
              type="button"
            >
              <Icon name="menu" size={22} />
            </ActionButton>
            <span className="figma-admin-section-title">{t(activeNavigationLabel)}</span>
          </>
        }
        onSearchChange={(value) => {
          setSearchQuery(value);
          setSearchMessage('');
        }}
        onSearchSubmit={submitAdminSearch}
        searchPlaceholder={t('Go to page')}
        searchValue={searchQuery}
        trailing={
          <>
            <LanguageSelect compact />
            <div className="admin-topbar-user">
              <span className="avatar">{initials(user.fullName)}</span>
              <span>
                <strong>{user.fullName}</strong>
                <small>
                  {user.roles.map((role) => t(role.replaceAll('_', ' '))).join(' • ') ||
                    t('No active role')}
                </small>
              </span>
            </div>
            <ActionButton
              aria-label={t('Sign out')}
              className="icon-button"
              onClick={handleSignOut}
              type="button"
            >
              <Icon name="logout" size={18} />
            </ActionButton>
          </>
        }
      />

      {searchMessage && (
        <p className="admin-search-feedback" role="status">
          {searchMessage}
        </p>
      )}

      <div className="figma-admin-contextbar">
        <span>{t('Home')}</span>
        <b aria-hidden="true">›</b>
        <strong>{t(activeNavigationLabel)}</strong>
        <small>
          {isSwitchingBranch
            ? t('Switching branch')
            : currentBranch
              ? `${t('Working in')}: ${currentBranch.name} · ${currentBranch.code}`
              : t('Branch context')}
        </small>
      </div>

      <main className="dashboard-main">
        <Outlet key={currentBranchId} />
      </main>
    </div>
  );
}

function initials(value: string): string {
  return value
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('');
}

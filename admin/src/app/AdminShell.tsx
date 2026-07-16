import { useEffect, useMemo, useState } from 'react';
import { NavLink, Outlet, useNavigate } from 'react-router';
import { administrationConsolePermissions } from '../core/permissions';
import { FlaticonIcon, type FlaticonAssetName } from '../shared/FlaticonIcon';
import { BrandMark, Icon } from '../shared/ui';
import { useAuth } from './AuthProvider';
import { LanguageSelect, useLocale } from './LocaleProvider';

interface NavigationItem {
  label: string;
  asset: FlaticonAssetName;
  path?: string;
  requiredPermission?: string;
  requiredPermissions?: readonly string[];
  badge?: string;
}

const navigationItems: NavigationItem[] = [
  { label: 'Overview', asset: 'overview', path: '/dashboard' },
  { label: 'Services', asset: 'services', path: '/services', requiredPermission: 'services.view' },
  { label: 'Packages', asset: 'packages', path: '/service-packages', requiredPermission: 'services.view' },
  { label: 'Customers', asset: 'customers', path: '/customers', requiredPermission: 'customers.view' },
  { label: 'Membership Plans', asset: 'membership', path: '/membership-plans', requiredPermission: 'membership.view' },
  { label: 'Subscriptions', asset: 'subscriptions', path: '/membership-subscriptions', requiredPermission: 'membership.view' },
  { label: 'Loyalty', asset: 'loyalty', path: '/loyalty', requiredPermission: 'loyalty.view' },
  { label: 'Employees', asset: 'employees', path: '/employees', requiredPermission: 'employees.view' },
  { label: 'Appointments', asset: 'appointments', path: '/appointments', requiredPermission: 'appointments.view' },
  { label: 'Products & Stock', asset: 'products', path: '/products', requiredPermission: 'products.view' },
  { label: 'Administration', asset: 'administration', path: '/administration', requiredPermissions: administrationConsolePermissions },
  { label: 'Reports', asset: 'reports', badge: 'Later' },
];

export function AdminShell() {
  const navigate = useNavigate();
  const { session, signOut } = useAuth();
  const { t } = useLocale();
  const [isSidebarOpen, setIsSidebarOpen] = useState(false);
  const user = session?.user;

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

  const visibleNavigationItems = useMemo(() => {
    if (!user) return [];
    const permissions = new Set(user.permissions);
    return navigationItems.filter((item) => {
      if (item.requiredPermission && !permissions.has(item.requiredPermission)) return false;
      return !item.requiredPermissions ||
        item.requiredPermissions.every((permission) => permissions.has(permission));
    });
  }, [user]);

  if (!user) return null;

  function handleSignOut() {
    setIsSidebarOpen(false);
    signOut();
    navigate('/login', { replace: true });
  }

  return (
    <div className="dashboard-shell">
      <button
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
          <BrandMark compact />
          <button
            aria-label={t('Close menu')}
            className="icon-button icon-button--dark sidebar__close"
            onClick={() => setIsSidebarOpen(false)}
            type="button"
          >
            <Icon name="close" size={20} />
          </button>
        </div>

        <div className="sidebar__workspace">
          <span className="sidebar__workspace-icon"><FlaticonIcon name="branch" size={28} /></span>
          <span>
            <small>{t('Current workspace')}</small>
            <strong>{t('Salon Administration')}</strong>
          </span>
          <span className="status-dot" title={t('Connected')} />
        </div>

        <nav className="sidebar__nav" aria-label={t('Workspace')}>
          <small className="sidebar__label">{t('Workspace')}</small>
          {visibleNavigationItems.map((item) =>
            item.path ? (
              <NavLink
                className={({ isActive }) => `sidebar-link ${isActive ? 'is-active' : ''}`}
                key={item.label}
                onClick={() => setIsSidebarOpen(false)}
                to={item.path}
              >
                <span className="sidebar-link__asset"><FlaticonIcon name={item.asset} size={29} /></span>
                <span>{t(item.label)}</span>
              </NavLink>
            ) : (
              <button className="sidebar-link" disabled key={item.label} type="button">
                <span className="sidebar-link__asset"><FlaticonIcon name={item.asset} size={29} /></span>
                <span>{t(item.label)}</span>
                {item.badge && <small>{t(item.badge)}</small>}
              </button>
            ),
          )}
        </nav>

        <div className="sidebar__locale"><LanguageSelect compact /></div>
        <a
          className="flaticon-attribution"
          href="https://www.flaticon.com/stickers-pack/creativity-10"
          rel="noreferrer"
          target="_blank"
        >
          Icons by Flaticon
        </a>

        <div className="sidebar__footer">
          <div className="sidebar-user">
            <span className="avatar">{initials(user.fullName)}</span>
            <span>
              <strong>{user.fullName}</strong>
              <small>{user.roles.map((role) => t(role.replaceAll('_', ' '))).join(' • ') || t('No active role')}</small>
            </span>
          </div>
          <button
            aria-label={t('Sign out')}
            className="sidebar-logout"
            onClick={handleSignOut}
            type="button"
          >
            <Icon name="logout" size={18} />
          </button>
        </div>
      </aside>

      <main className="dashboard-main">
        <button
          aria-controls="dashboard-navigation"
          aria-expanded={isSidebarOpen}
          aria-label={t('Open navigation')}
          className="icon-button dashboard-mobile-menu"
          onClick={() => setIsSidebarOpen(true)}
          type="button"
        >
          <Icon name="menu" size={22} />
        </button>
        <Outlet />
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

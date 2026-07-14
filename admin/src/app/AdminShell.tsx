import { NavLink, Outlet, useNavigate } from 'react-router';
import { useState } from 'react';
import { BrandMark, Icon, type IconName } from '../shared/ui';
import { useAuth } from './AuthProvider';

interface NavigationItem {
  label: string;
  icon: IconName;
  path?: string;
  requiredPermission?: string;
  requiredPermissions?: string[];
  badge?: string;
}

const administrationPermissions = [
  'users.view',
  'users.manage',
  'roles.manage',
  'branches.view',
  'branches.manage',
  'settings.currency.manage',
  'settings.tax.manage',
  'settings.payments.manage',
  'settings.languages.manage',
  'settings.branch.manage',
  'marketing.manage',
];

const navigationItems: NavigationItem[] = [
  { label: 'Overview', icon: 'dashboard', path: '/dashboard' },
  {
    label: 'Services',
    icon: 'services',
    path: '/services',
    requiredPermission: 'services.view',
  },
  {
    label: 'Packages',
    icon: 'branch',
    path: '/service-packages',
    requiredPermission: 'services.view',
  },
  {
    label: 'Customers',
    icon: 'customers',
    path: '/customers',
    requiredPermission: 'customers.view',
  },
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
  {
    label: 'Loyalty',
    icon: 'sparkles',
    path: '/loyalty',
    requiredPermission: 'loyalty.view',
  },
  {
    label: 'Administration',
    icon: 'settings',
    path: '/administration',
    requiredPermissions: administrationPermissions,
  },
  { label: 'Appointments', icon: 'calendar', badge: 'Next' },
  { label: 'Reports', icon: 'reports', badge: 'Next' },
];

export function AdminShell() {
  const navigate = useNavigate();
  const { session, signOut } = useAuth();
  const [isSidebarOpen, setIsSidebarOpen] = useState(false);
  const user = session?.user;

  if (!user) {
    return null;
  }

  const visibleNavigationItems = navigationItems.filter((item) => {
    if (item.requiredPermission && !user.permissions.includes(item.requiredPermission)) {
      return false;
    }

    return !item.requiredPermissions ||
      item.requiredPermissions.every((permission) => user.permissions.includes(permission));
  });

  function handleSignOut() {
    signOut();
    navigate('/login', { replace: true });
  }

  return (
    <div className="dashboard-shell">
      <button
        aria-label="Close navigation"
        className={`sidebar-backdrop ${isSidebarOpen ? 'is-visible' : ''}`}
        onClick={() => setIsSidebarOpen(false)}
        type="button"
      />

      <aside
        className={`sidebar ${isSidebarOpen ? 'is-open' : ''}`}
        id="dashboard-navigation"
      >
        <div className="sidebar__header">
          <BrandMark compact />
          <button
            aria-label="Close menu"
            className="icon-button icon-button--dark sidebar__close"
            onClick={() => setIsSidebarOpen(false)}
            type="button"
          >
            <Icon name="close" size={20} />
          </button>
        </div>

        <div className="sidebar__workspace">
          <span className="sidebar__workspace-icon">
            <Icon name="building" size={18} />
          </span>
          <span>
            <small>Current workspace</small>
            <strong>Salon Administration</strong>
          </span>
          <span className="status-dot" title="Connected" />
        </div>

        <nav className="sidebar__nav" aria-label="Primary navigation">
          <small className="sidebar__label">Workspace</small>
          {visibleNavigationItems.map((item) =>
            item.path ? (
              <NavLink
                className={({ isActive }) =>
                  `sidebar-link ${isActive ? 'is-active' : ''}`
                }
                key={item.label}
                onClick={() => setIsSidebarOpen(false)}
                to={item.path}
              >
                <Icon name={item.icon} size={19} />
                <span>{item.label}</span>
              </NavLink>
            ) : (
              <button
                className="sidebar-link"
                disabled
                key={item.label}
                type="button"
              >
                <Icon name={item.icon} size={19} />
                <span>{item.label}</span>
                {item.badge && <small>{item.badge}</small>}
              </button>
            ),
          )}
        </nav>

        <div className="sidebar__footer">
          <div className="sidebar-user">
            <span className="avatar">{initials(user.fullName)}</span>
            <span>
              <strong>{user.fullName}</strong>
              <small>{user.roles.join(' • ')}</small>
            </span>
          </div>
          <button
            aria-label="Sign out"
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
          aria-label="Open navigation"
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

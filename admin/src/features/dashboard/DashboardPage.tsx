import { useMemo, useState } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { BrandMark, Button, Icon, type IconName } from '../../shared/ui';

const navigationItems: Array<{
  label: string;
  icon: IconName;
  active?: boolean;
  badge?: string;
}> = [
  { label: 'Overview', icon: 'dashboard', active: true },
  { label: 'Appointments', icon: 'calendar', badge: 'Next' },
  { label: 'Customers', icon: 'customers', badge: 'Next' },
  { label: 'Services', icon: 'services', badge: 'Next' },
  { label: 'Reports', icon: 'reports', badge: 'Next' },
  { label: 'Settings', icon: 'settings', badge: 'Next' },
];

export function DashboardPage() {
  const navigate = useNavigate();
  const { session, signOut } = useAuth();
  const [isSidebarOpen, setIsSidebarOpen] = useState(false);

  const user = session?.user;
  const firstName = user?.fullName.split(' ')[0] || 'Owner';
  const expiryLabel = useMemo(() => {
    if (!session) return 'Unavailable';
    return new Intl.DateTimeFormat(undefined, {
      dateStyle: 'medium',
      timeStyle: 'short',
    }).format(new Date(session.expiresAtUtc));
  }, [session]);

  if (!session || !user) {
    return null;
  }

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

      <aside className={`sidebar ${isSidebarOpen ? 'is-open' : ''}`}>
        <div className="sidebar__header">
          <BrandMark />
          <button className="icon-button icon-button--dark sidebar__close" type="button" onClick={() => setIsSidebarOpen(false)} aria-label="Close menu">
            <Icon name="close" size={20} />
          </button>
        </div>

        <div className="sidebar__workspace">
          <span className="sidebar__workspace-icon"><Icon name="building" size={18} /></span>
          <span><small>Current workspace</small><strong>Salon Administration</strong></span>
          <span className="status-dot" title="Connected" />
        </div>

        <nav className="sidebar__nav" aria-label="Primary navigation">
          <small className="sidebar__label">Workspace</small>
          {navigationItems.map((item) => (
            <button
              className={`sidebar-link ${item.active ? 'is-active' : ''}`}
              disabled={!item.active}
              key={item.label}
              type="button"
            >
              <Icon name={item.icon} size={19} />
              <span>{item.label}</span>
              {item.badge && <small>{item.badge}</small>}
            </button>
          ))}
        </nav>

        <div className="sidebar__footer">
          <div className="sidebar-user">
            <span className="avatar">{initials(user.fullName)}</span>
            <span><strong>{user.fullName}</strong><small>{user.roles.join(' • ')}</small></span>
          </div>
          <button className="sidebar-logout" onClick={handleSignOut} type="button" aria-label="Sign out">
            <Icon name="logout" size={18} />
          </button>
        </div>
      </aside>

      <main className="dashboard-main">
        <header className="topbar">
          <button className="icon-button mobile-menu" type="button" onClick={() => setIsSidebarOpen(true)} aria-label="Open menu">
            <Icon name="menu" size={21} />
          </button>
          <div className="topbar__title">
            <small>Owner workspace</small>
            <strong>Overview</strong>
          </div>
          <div className="topbar__actions">
            <span className="connection-pill"><span className="status-dot" /> API connected</span>
            <span className="topbar-avatar">{initials(user.fullName)}</span>
          </div>
        </header>

        <div className="dashboard-content">
          <section className="welcome-panel">
            <div>
              <span className="eyebrow">Secure session active</span>
              <h1>Good to see you, {firstName}.</h1>
              <p>Your salon foundation is connected. We can now add each business module inside this same enterprise workspace.</p>
            </div>
            <div className="welcome-panel__seal">
              <span><Icon name="shield" size={28} /></span>
              <div><small>Access level</small><strong>{user.userType}</strong><p>{user.roles.length} active role</p></div>
            </div>
          </section>

          <section className="metric-grid" aria-label="Workspace status">
            <article className="metric-card">
              <span className="metric-card__icon metric-card__icon--success"><Icon name="check" size={21} /></span>
              <div><small>System status</small><strong>Ready</strong><p>Setup and authentication verified</p></div>
            </article>
            <article className="metric-card">
              <span className="metric-card__icon"><Icon name="branch" size={21} /></span>
              <div><small>Default branch</small><strong>Active</strong><p title={user.defaultBranchId}>{shortId(user.defaultBranchId)}</p></div>
            </article>
            <article className="metric-card">
              <span className="metric-card__icon"><Icon name="shield" size={21} /></span>
              <div><small>Permissions loaded</small><strong>{user.permissions.length}</strong><p>Live from role assignments</p></div>
            </article>
            <article className="metric-card">
              <span className="metric-card__icon"><Icon name="lock" size={21} /></span>
              <div><small>Session expires</small><strong>Protected</strong><p>{expiryLabel}</p></div>
            </article>
          </section>

          <div className="dashboard-grid">
            <section className="panel module-panel">
              <div className="panel__header">
                <div><span className="eyebrow">Build sequence</span><h2>Business modules</h2><p>Modules will activate here as their backend contracts become ready.</p></div>
                <span className="panel-status"><span className="status-dot" /> Foundation live</span>
              </div>
              <div className="module-list">
                {[
                  { icon: 'customers' as IconName, title: 'Customer Management', description: 'Profiles, history, notes and salon-level customer records.' },
                  { icon: 'services' as IconName, title: 'Services & Pricing', description: 'Categories, translations, duration and branch pricing.' },
                  { icon: 'calendar' as IconName, title: 'Appointments', description: 'Bookings, walk-ins, assignment and schedule control.' },
                  { icon: 'reports' as IconName, title: 'Reports', description: 'Real business metrics after transactional modules are active.' },
                ].map((module, index) => (
                  <article className="module-row" key={module.title}>
                    <span className="module-row__index">{String(index + 1).padStart(2, '0')}</span>
                    <span className="module-row__icon"><Icon name={module.icon} size={20} /></span>
                    <div><strong>{module.title}</strong><p>{module.description}</p></div>
                    <span className="module-row__badge">Planned</span>
                  </article>
                ))}
              </div>
            </section>

            <aside className="panel account-panel">
              <div className="panel__header"><div><span className="eyebrow">Signed-in owner</span><h2>Account context</h2></div></div>
              <div className="account-card">
                <span className="account-card__avatar">{initials(user.fullName)}</span>
                <strong>{user.fullName}</strong>
                <p>{user.email || user.phone || 'Owner account'}</p>
              </div>
              <dl className="detail-list">
                <div><dt>Role</dt><dd>{user.roles.join(', ')}</dd></div>
                <div><dt>User type</dt><dd>{user.userType}</dd></div>
                <div><dt>Salon ID</dt><dd title={user.salonId}>{shortId(user.salonId)}</dd></div>
                <div><dt>Branch ID</dt><dd title={user.defaultBranchId}>{shortId(user.defaultBranchId)}</dd></div>
              </dl>
              <Button variant="secondary" leadingIcon="logout" onClick={handleSignOut}>Sign out</Button>
            </aside>
          </div>
        </div>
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

function shortId(value: string): string {
  return `${value.slice(0, 8)}…${value.slice(-4)}`;
}

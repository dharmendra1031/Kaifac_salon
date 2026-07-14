import { useMemo } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { Button, Icon, type IconName } from '../../shared/ui';

export function DashboardPage() {
  const navigate = useNavigate();
  const { session, signOut } = useAuth();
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
    <div className="dashboard-content">
      <section className="welcome-panel">
        <div>
          <span className="eyebrow">Secure session active</span>
          <h1>Good to see you, {firstName}.</h1>
          <p>
            Your salon foundation and current master-data modules are connected.
            Continue through the permission-aware workspace navigation.
          </p>
        </div>
        <div className="welcome-panel__seal">
          <span><Icon name="shield" size={28} /></span>
          <div>
            <small>Access level</small>
            <strong>{user.userType}</strong>
            <p>{user.roles.length} active role</p>
          </div>
        </div>
      </section>

      <section className="metric-grid" aria-label="Workspace status">
        <article className="metric-card">
          <span className="metric-card__icon metric-card__icon--success">
            <Icon name="check" size={21} />
          </span>
          <div>
            <small>System status</small>
            <strong>Ready</strong>
            <p>Setup and authentication verified</p>
          </div>
        </article>
        <article className="metric-card">
          <span className="metric-card__icon"><Icon name="branch" size={21} /></span>
          <div>
            <small>Default branch</small>
            <strong>Active</strong>
            <p title={user.defaultBranchId}>{shortId(user.defaultBranchId)}</p>
          </div>
        </article>
        <article className="metric-card">
          <span className="metric-card__icon"><Icon name="shield" size={21} /></span>
          <div>
            <small>Permissions loaded</small>
            <strong>{user.permissions.length}</strong>
            <p>Live from role assignments</p>
          </div>
        </article>
        <article className="metric-card">
          <span className="metric-card__icon"><Icon name="lock" size={21} /></span>
          <div>
            <small>Session expires</small>
            <strong>Protected</strong>
            <p>{expiryLabel}</p>
          </div>
        </article>
      </section>

      <div className="dashboard-grid">
        <section className="panel module-panel">
          <div className="panel__header">
            <div>
              <span className="eyebrow">Implementation status</span>
              <h2>Business modules</h2>
              <p>Only completed modules are marked live. Transactional modules remain planned.</p>
            </div>
            <span className="panel-status">
              <span className="status-dot" /> Foundation live
            </span>
          </div>
          <div className="module-list">
            {[
              {
                icon: 'services' as IconName,
                title: 'Services & Pricing',
                description: 'Bilingual categories, services, duration and base pricing.',
                status: 'Live',
              },
              {
                icon: 'branch' as IconName,
                title: 'Service Packages',
                description: 'Package items, branch availability and branch price rules.',
                status: 'Live',
              },
              {
                icon: 'customers' as IconName,
                title: 'Customer Management',
                description: 'Privacy-aware profiles, contact details, notes and lifecycle.',
                status: 'Live',
              },
              {
                icon: 'customers' as IconName,
                title: 'Memberships',
                description: 'Membership plans, customer subscriptions, renewals and cancellations.',
                status: 'Live',
              },
              {
                icon: 'calendar' as IconName,
                title: 'Appointments',
                description: 'Bookings, walk-ins, assignment and schedule control.',
                status: 'Planned',
              },
              {
                icon: 'reports' as IconName,
                title: 'Reports',
                description: 'Real metrics after transactional modules are active.',
                status: 'Planned',
              },
            ].map((module, index) => (
              <article className="module-row" key={module.title}>
                <span className="module-row__index">
                  {String(index + 1).padStart(2, '0')}
                </span>
                <span className="module-row__icon">
                  <Icon name={module.icon} size={20} />
                </span>
                <div>
                  <strong>{module.title}</strong>
                  <p>{module.description}</p>
                </div>
                <span className="module-row__badge">{module.status}</span>
              </article>
            ))}
          </div>
        </section>

        <aside className="panel account-panel">
          <div className="panel__header">
            <div>
              <span className="eyebrow">Signed-in owner</span>
              <h2>Account context</h2>
            </div>
          </div>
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
          <Button variant="secondary" leadingIcon="logout" onClick={handleSignOut}>
            Sign out
          </Button>
        </aside>
      </div>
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

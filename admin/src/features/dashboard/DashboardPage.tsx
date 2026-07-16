import { useMemo } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { FlaticonIcon, type FlaticonAssetName } from '../../shared/FlaticonIcon';
import { Button } from '../../shared/ui';

export function DashboardPage() {
  const navigate = useNavigate();
  const { session, signOut } = useAuth();
  const { locale, t } = useLocale();
  const user = session?.user;
  const firstName = user?.fullName.split(/\s+/).filter(Boolean)[0] || t('Owner');
  const expiryLabel = useMemo(() => {
    if (!session) return t('Unavailable');
    const expiresAt = new Date(session.expiresAtUtc);
    if (Number.isNaN(expiresAt.getTime())) return t('Unavailable');
    return new Intl.DateTimeFormat(locale === 'ar' ? 'ar-KW' : 'en', {
      dateStyle: 'medium',
      timeStyle: 'short',
    }).format(expiresAt);
  }, [locale, session, t]);

  if (!session || !user) return null;

  function handleSignOut() {
    signOut();
    navigate('/login', { replace: true });
  }

  const modules: Array<{
    asset: FlaticonAssetName;
    title: string;
    description: string;
    status: 'Live' | 'Planned';
  }> = [
    {
      asset: 'services',
      title: t('Services & Pricing'),
      description: t('Bilingual categories, services, duration and base pricing.'),
      status: 'Live',
    },
    {
      asset: 'packages',
      title: t('Service Packages'),
      description: t('Package items, branch availability and branch price rules.'),
      status: 'Live',
    },
    {
      asset: 'customers',
      title: t('Customer Management'),
      description: t('Privacy-aware profiles, contact details, notes and lifecycle.'),
      status: 'Live',
    },
    {
      asset: 'membership',
      title: t('Memberships'),
      description: t('Membership plans, customer subscriptions, renewals and cancellations.'),
      status: 'Live',
    },
    {
      asset: 'appointments',
      title: t('Appointments'),
      description: t('Bookings, walk-ins, assignment and schedule control.'),
      status: 'Live',
    },
    {
      asset: 'reports',
      title: t('Reports'),
      description: t('Real metrics after transactional modules are active.'),
      status: 'Planned',
    },
  ];

  return (
    <div className="dashboard-content">
      <section className="welcome-panel">
        <div>
          <span className="eyebrow">{t('Secure session active')}</span>
          <h1>{t('Good to see you, {name}.', { name: firstName })}</h1>
          <p>{t('Your salon foundation and current master-data modules are connected. Continue through the permission-aware workspace navigation.')}</p>
        </div>
        <div className="welcome-panel__seal">
          <span><FlaticonIcon name="administration" size={52} /></span>
          <div>
            <small>{t('Access level')}</small>
            <strong>{user.userType}</strong>
            <p>{t('{count} active roles', { count: user.roles.length })}</p>
          </div>
        </div>
      </section>

      <section className="metric-grid" aria-label={t('Workspace status')}>
        <article className="metric-card metric-card--green">
          <span className="metric-card__icon"><FlaticonIcon name="system" size={44} /></span>
          <div><small>{t('System status')}</small><strong>{t('Ready')}</strong><p>{t('Setup and authentication verified')}</p></div>
        </article>
        <article className="metric-card metric-card--blue">
          <span className="metric-card__icon"><FlaticonIcon name="branch" size={44} /></span>
          <div><small>{t('Default branch')}</small><strong>{t('Active')}</strong><p title={user.defaultBranchId}>{shortId(user.defaultBranchId)}</p></div>
        </article>
        <article className="metric-card metric-card--orange">
          <span className="metric-card__icon"><FlaticonIcon name="permissions" size={44} /></span>
          <div><small>{t('Permissions loaded')}</small><strong>{user.permissions.length}</strong><p>{t('Live from role assignments')}</p></div>
        </article>
        <article className="metric-card metric-card--pink">
          <span className="metric-card__icon"><FlaticonIcon name="session" size={44} /></span>
          <div><small>{t('Session expires')}</small><strong>{t('Protected')}</strong><p>{expiryLabel}</p></div>
        </article>
      </section>

      <div className="dashboard-grid">
        <section className="panel module-panel">
          <div className="panel__header">
            <div>
              <span className="eyebrow">{t('Implementation status')}</span>
              <h2>{t('Business modules')}</h2>
              <p>{t('Only completed modules are marked live. Transactional modules remain planned.')}</p>
            </div>
            <span className="panel-status"><span className="status-dot" /> {t('Foundation live')}</span>
          </div>
          <div className="module-list">
            {modules.map((module, index) => (
              <article className="module-row" key={module.title}>
                <span className="module-row__index">{String(index + 1).padStart(2, '0')}</span>
                <span className="module-row__icon"><FlaticonIcon name={module.asset} size={38} /></span>
                <div><strong>{module.title}</strong><p>{module.description}</p></div>
                <span className={`module-row__badge ${module.status === 'Live' ? 'is-live' : 'is-planned'}`}>{t(module.status)}</span>
              </article>
            ))}
          </div>
        </section>

        <aside className="panel account-panel">
          <div className="panel__header"><div><span className="eyebrow">{t('Signed-in owner')}</span><h2>{t('Account context')}</h2></div></div>
          <div className="account-card">
            <span className="account-card__avatar">{initials(user.fullName)}</span>
            <strong>{user.fullName}</strong>
            <p>{user.email || user.phone || t('Owner account')}</p>
          </div>
          <dl className="detail-list">
            <div><dt>{t('Role')}</dt><dd>{user.roles.join(', ') || t('Unavailable')}</dd></div>
            <div><dt>{t('User type')}</dt><dd>{user.userType}</dd></div>
            <div><dt>{t('Salon ID')}</dt><dd title={user.salonId}>{shortId(user.salonId)}</dd></div>
            <div><dt>{t('Branch ID')}</dt><dd title={user.defaultBranchId}>{shortId(user.defaultBranchId)}</dd></div>
          </dl>
          <Button variant="secondary" leadingIcon="logout" onClick={handleSignOut}>{t('Sign out')}</Button>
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
  if (value.length <= 14) return value;
  return `${value.slice(0, 8)}…${value.slice(-4)}`;
}

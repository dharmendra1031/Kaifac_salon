import { useMemo } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { Button, Icon, type IconName } from '../../shared/ui';

interface DashboardAction {
  icon: IconName;
  title: string;
  description: string;
  path: string;
  label: string;
  requiredPermission?: string;
  anyPermissions?: readonly string[];
}

export function DashboardPage() {
  const navigate = useNavigate();
  const { session, signOut } = useAuth();
  const { locale, t } = useLocale();
  const user = session?.user;
  const firstName = user?.fullName.split(/\s+/).filter(Boolean)[0] || t('Owner');

  const todayLabel = useMemo(() => new Intl.DateTimeFormat(locale === 'ar' ? 'ar-KW' : 'en', {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
  }).format(new Date()), [locale]);

  if (!session || !user) return null;

  function handleSignOut() {
    signOut();
    navigate('/login', { replace: true });
  }

  const permissions = new Set(user.permissions);
  const actions: DashboardAction[] = [
    {
      icon: 'calendar',
      title: t('Appointments'),
      description: t('Manage bookings, walk-ins and employee schedules.'),
      path: '/appointments',
      label: t('Open schedule'),
      requiredPermission: 'appointments.view',
    },
    {
      icon: 'customers',
      title: t('Customers'),
      description: t('Open customer profiles, notes, memberships and loyalty details.'),
      path: '/customers',
      label: t('View customers'),
      requiredPermission: 'customers.view',
    },
    {
      icon: 'services',
      title: t('Services & Pricing'),
      description: t('Review services, duration, pricing and package availability.'),
      path: '/services',
      label: t('Manage services'),
      requiredPermission: 'services.view',
    },
    {
      icon: 'user',
      title: t('Team'),
      description: t('Manage employees, attendance, commissions and payroll.'),
      path: '/employees',
      label: t('Open team'),
      requiredPermission: 'employees.view',
    },
    {
      icon: 'branch',
      title: t('Inventory & Purchase'),
      description: t('Review stock, suppliers, purchase orders and goods receipts.'),
      path: '/inventory',
      label: t('Open inventory'),
      anyPermissions: ['inventory.view', 'purchase.view', 'products.view'],
    },
    {
      icon: 'customers',
      title: t('Memberships'),
      description: t('Manage membership plans, customer subscriptions and renewals.'),
      path: '/membership-plans',
      label: t('Open memberships'),
      requiredPermission: 'membership.view',
    },
    {
      icon: 'sparkles',
      title: t('Loyalty'),
      description: t('Manage rewards, points and customer retention.'),
      path: '/loyalty',
      label: t('Open loyalty'),
      requiredPermission: 'loyalty.view',
    },
  ];

  const visibleActions = actions.filter((action) => {
    if (action.requiredPermission && !permissions.has(action.requiredPermission)) return false;
    if (action.anyPermissions && !action.anyPermissions.some((permission) => permissions.has(permission))) return false;
    return true;
  });

  const primaryActions = visibleActions.slice(0, 4);

  return (
    <div className="dashboard-content">
      <section className="welcome-panel">
        <div>
          <span className="eyebrow">{t('Salon overview')}</span>
          <h1>{t('Welcome back, {name}.', { name: firstName })}</h1>
          <p>{t('Run today’s salon operations, customer service and team work from one place.')}</p>
        </div>
        <div className="welcome-panel__seal">
          <span><Icon name="calendar" size={28} /></span>
          <div>
            <small>{t('Today')}</small>
            <strong>{todayLabel}</strong>
            <p>{t('Ready for service')}</p>
          </div>
        </div>
      </section>

      <section className="metric-grid" aria-label={t('Quick actions')}>
        {primaryActions.map((action) => (
          <article className="metric-card" key={action.path}>
            <span className="metric-card__icon"><Icon name={action.icon} size={21} /></span>
            <div>
              <small>{t('Quick access')}</small>
              <strong>{action.title}</strong>
              <p>{action.description}</p>
              <Button onClick={() => navigate(action.path)} variant="secondary">{action.label}</Button>
            </div>
          </article>
        ))}
      </section>

      <div className="dashboard-grid">
        <section className="panel module-panel">
          <div className="panel__header">
            <div>
              <span className="eyebrow">{t('Salon workspace')}</span>
              <h2>{t('Manage your daily operations')}</h2>
              <p>{t('Choose a section to continue. Only areas available to your role are shown.')}</p>
            </div>
            <span className="panel-status"><span className="status-dot" /> {t('Online')}</span>
          </div>
          <div className="module-list">
            {visibleActions.map((action, index) => (
              <article className="module-row" key={action.path}>
                <span className="module-row__index">{String(index + 1).padStart(2, '0')}</span>
                <span className="module-row__icon"><Icon name={action.icon} size={20} /></span>
                <div><strong>{action.title}</strong><p>{action.description}</p></div>
                <Button onClick={() => navigate(action.path)} variant="ghost">{action.label}</Button>
              </article>
            ))}
          </div>
        </section>

        <aside className="panel account-panel">
          <div className="panel__header">
            <div>
              <span className="eyebrow">{t('Salon account')}</span>
              <h2>{t('Signed-in profile')}</h2>
            </div>
          </div>
          <div className="account-card">
            <span className="account-card__avatar">{initials(user.fullName)}</span>
            <strong>{user.fullName}</strong>
            <p>{user.email || user.phone || t('Owner account')}</p>
          </div>
          <dl className="detail-list">
            <div><dt>{t('Role')}</dt><dd>{user.roles.map((role) => t(role.replaceAll('_', ' '))).join(', ') || t('Unavailable')}</dd></div>
            <div><dt>{t('Account type')}</dt><dd>{t(user.userType.replaceAll('_', ' '))}</dd></div>
            <div><dt>{t('Workspace')}</dt><dd>{t('Kaifac Salon')}</dd></div>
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

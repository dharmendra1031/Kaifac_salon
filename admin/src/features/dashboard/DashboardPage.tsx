import { useMemo } from 'react';
import { useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { PageHeader } from '../../shared/PageHeader';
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

  const primaryActions = visibleActions.slice(0, 3);
  const appointmentAction = visibleActions.find((action) => action.path === '/appointments');

  return (
    <div className="dashboard-content shopify-dashboard">
      <PageHeader
        badge={todayLabel}
        title={t('Welcome back, {name}', { name: firstName })}
        subtitle={t('Manage today’s salon work from one clear workspace.')}
        primaryAction={appointmentAction ? (
          <Button leadingIcon="calendar" onClick={() => navigate(appointmentAction.path)}>
            {appointmentAction.label}
          </Button>
        ) : undefined}
        secondaryActions={(
          <Button leadingIcon="logout" onClick={handleSignOut} variant="secondary">
            {t('Sign out')}
          </Button>
        )}
      />

      {primaryActions.length > 0 && (
        <section className="shopify-summary-grid" aria-label={t('Quick actions')}>
          {primaryActions.map((action) => (
            <article className="shopify-summary-card" key={action.path}>
              <div className="shopify-summary-card__top">
                <div>
                  <h2>{action.title}</h2>
                  <p>{action.description}</p>
                </div>
                <span className="shopify-summary-card__icon">
                  <Icon name={action.icon} size={18} />
                </span>
              </div>
              <Button onClick={() => navigate(action.path)} variant="secondary">
                {action.label}
              </Button>
            </article>
          ))}
        </section>
      )}

      <div className="shopify-dashboard-grid">
        <section className="shopify-section">
          <header className="shopify-section__header">
            <div>
              <h2>{t('Daily operations')}</h2>
              <p>{t('Only sections available to your role are shown.')}</p>
            </div>
            <span className="page-header__badge"><span className="status-dot" /> {t('Online')}</span>
          </header>

          <div className="shopify-operation-list">
            {visibleActions.map((action) => (
              <article className="shopify-operation-row" key={action.path}>
                <span className="shopify-operation-row__icon">
                  <Icon name={action.icon} size={18} />
                </span>
                <div>
                  <strong>{action.title}</strong>
                  <p>{action.description}</p>
                </div>
                <Button onClick={() => navigate(action.path)} variant="ghost">
                  {action.label}
                </Button>
              </article>
            ))}
          </div>
        </section>

        <aside className="shopify-section">
          <header className="shopify-section__header">
            <div>
              <h2>{t('Account')}</h2>
              <p>{t('Current signed-in profile')}</p>
            </div>
          </header>

          <dl className="shopify-side-list">
            <div><dt>{t('Name')}</dt><dd>{user.fullName}</dd></div>
            <div><dt>{t('Role')}</dt><dd>{user.roles.map((role) => t(role.replaceAll('_', ' '))).join(', ') || t('Unavailable')}</dd></div>
            <div><dt>{t('Account type')}</dt><dd>{t(user.userType.replaceAll('_', ' '))}</dd></div>
            <div><dt>{t('Workspace')}</dt><dd>{t('Kaifac Salon')}</dd></div>
          </dl>
        </aside>
      </div>
    </div>
  );
}

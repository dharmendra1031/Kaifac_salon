import type { ReactNode } from 'react';
import { useAdminLocaleContext } from '../app/LocaleContext';
import { Icon, type IconName } from './ui';

interface PageHeaderProps {
  title: string;
  subtitle?: string;
  breadcrumbs?: string[];
  badge?: ReactNode;
  primaryAction?: ReactNode;
  secondaryActions?: ReactNode;
}

export function PageHeader({
  title,
  subtitle,
  breadcrumbs = [],
  badge,
  primaryAction,
  secondaryActions,
}: PageHeaderProps) {
  const { t } = useAdminLocaleContext();
  const visualIcon = pageIcon(title);

  return (
    <header className="page-header">
      {breadcrumbs.length > 0 && (
        <nav aria-label={t('Breadcrumb')} className="page-header__breadcrumbs">
          {breadcrumbs.map((item, index) => (
            <span key={`${item}-${index}`}>
              {index > 0 && <span aria-hidden="true">/</span>}
              <span>{item}</span>
            </span>
          ))}
        </nav>
      )}

      <div className="page-header__row">
        <span className="page-header__visual" aria-hidden="true">
          <Icon name={visualIcon} size={28} />
        </span>
        <div className="page-header__copy">
          <div className="page-header__title-row">
            <h1>{title}</h1>
            {badge && <span className="page-header__badge">{badge}</span>}
          </div>
          {subtitle && <p>{subtitle}</p>}
        </div>

        {(secondaryActions || primaryAction) && (
          <div className="page-header__actions">
            {secondaryActions && (
              <div className="page-header__secondary-actions">{secondaryActions}</div>
            )}
            {primaryAction}
          </div>
        )}
      </div>
    </header>
  );
}

function pageIcon(title: string): IconName {
  const normalized = title.trim().toLocaleLowerCase();
  if (normalized.includes('dashboard')) return 'dashboard';
  if (normalized.includes('appointment') || normalized.includes('attendance')) return 'calendar';
  if (
    normalized.includes('customer') ||
    normalized.includes('membership') ||
    normalized.includes('subscription')
  )
    return 'customers';
  if (normalized.includes('loyalty')) return 'sparkles';
  if (normalized.includes('employee')) return 'user';
  if (normalized.includes('service')) return 'services';
  if (normalized.includes('product')) return 'services';
  if (normalized.includes('inventory') || normalized.includes('package')) return 'branch';
  if (
    normalized.includes('report') ||
    normalized.includes('commission') ||
    normalized.includes('payroll')
  )
    return 'reports';
  if (normalized.includes('administration') || normalized.includes('setting')) return 'settings';
  return 'building';
}

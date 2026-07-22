import type { ReactNode } from 'react';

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
  return (
    <header className="page-header">
      {breadcrumbs.length > 0 && (
        <nav aria-label="Breadcrumb" className="page-header__breadcrumbs">
          {breadcrumbs.map((item, index) => (
            <span key={`${item}-${index}`}>
              {index > 0 && <span aria-hidden="true">/</span>}
              <span>{item}</span>
            </span>
          ))}
        </nav>
      )}

      <div className="page-header__row">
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

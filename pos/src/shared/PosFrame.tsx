import type { ReactNode } from 'react';

export interface PosNavigationItem {
  id: string;
  label: string;
  icon: ReactNode;
  isActive?: boolean;
  onSelect: () => void;
}

export function PosFrame({
  appName,
  children,
  navigation,
  subtitle,
  userMeta,
  userName,
}: {
  appName: string;
  children: ReactNode;
  navigation: PosNavigationItem[];
  subtitle: string;
  userMeta: string;
  userName: string;
}) {
  return (
    <div className="pos-frame">
      <aside className="pos-rail" aria-label={subtitle}>
        <div className="pos-brand" aria-label={appName}>
          <span className="pos-brand__mark">K</span>
          <span className="pos-brand__copy">
            <strong>{appName}</strong>
            <small>{subtitle}</small>
          </span>
        </div>

        <nav className="pos-navigation" aria-label={subtitle}>
          {navigation.map((item) => (
            <button
              aria-current={item.isActive ? 'page' : undefined}
              className={item.isActive ? 'is-active' : ''}
              key={item.id}
              onClick={item.onSelect}
              type="button"
            >
              <span aria-hidden="true">{item.icon}</span>
              <strong>{item.label}</strong>
            </button>
          ))}
        </nav>

        <div className="pos-rail__footer">
          <span className="pos-avatar" aria-hidden="true">{initials(userName)}</span>
          <span>
            <strong>{userName}</strong>
            <small>{userMeta}</small>
          </span>
        </div>
      </aside>

      <div className="pos-stage">{children}</div>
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

import type { ReactNode } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import { PosShell } from './PosShell';

type PosNavIconName = 'sale' | 'search' | 'cart';

export function PremiumPosShell({
  languageControl,
  session,
  onLogout,
}: {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
}) {
  const { t } = usePosLocale();

  function focusPanel(selector: string) {
    document.querySelector(selector)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  return (
    <div className="premium-pos-frame">
      <aside className="premium-pos-rail" aria-label={t('pointOfSale')}>
        <div className="premium-pos-brand" aria-label={t('appName')}>
          <span className="premium-pos-brand__mark">K</span>
          <span className="premium-pos-brand__copy">
            <strong>{t('appName')}</strong>
            <small>{t('pointOfSale')}</small>
          </span>
        </div>

        <nav className="premium-pos-nav" aria-label={t('pointOfSale')}>
          <button className="is-active" onClick={() => focusPanel('.catalog-panel')} type="button">
            <span aria-hidden="true"><PosNavIcon name="sale" /></span>
            <strong>{t('newSale')}</strong>
          </button>
          <button onClick={() => focusPanel('.catalog-panel')} type="button">
            <span aria-hidden="true"><PosNavIcon name="search" /></span>
            <strong>{t('searchCatalog')}</strong>
          </button>
          <button onClick={() => focusPanel('.cart-panel')} type="button">
            <span aria-hidden="true"><PosNavIcon name="cart" /></span>
            <strong>{t('cart')}</strong>
          </button>
        </nav>

        <div className="premium-pos-rail__footer">
          <span className="premium-pos-avatar" aria-hidden="true">
            {initials(session.user.fullName)}
          </span>
          <span>
            <strong>{session.user.fullName}</strong>
            <small>{session.user.roles.map(formatRole).join(' · ') || formatRole(session.user.userType)}</small>
          </span>
        </div>
      </aside>

      <div className="premium-pos-stage">
        <PosShell
          languageControl={languageControl}
          session={session}
          onLogout={onLogout}
        />
      </div>
    </div>
  );
}

function PosNavIcon({ name }: { name: PosNavIconName }) {
  const paths = {
    sale: (
      <>
        <rect x="3" y="3" width="7" height="7" rx="1.5" />
        <rect x="14" y="3" width="7" height="7" rx="1.5" />
        <rect x="3" y="14" width="7" height="7" rx="1.5" />
        <path d="M14 17.5h7M17.5 14v7" />
      </>
    ),
    search: (
      <>
        <circle cx="11" cy="11" r="6.5" />
        <path d="m16 16 4.5 4.5" />
      </>
    ),
    cart: (
      <>
        <path d="M3 4h2l2.1 10.1a2 2 0 0 0 2 1.6h7.8a2 2 0 0 0 2-1.6L20 8H6" />
        <circle cx="9" cy="20" r="1" />
        <circle cx="17" cy="20" r="1" />
      </>
    ),
  } satisfies Record<PosNavIconName, ReactNode>;

  return (
    <svg
      aria-hidden="true"
      fill="none"
      height="18"
      viewBox="0 0 24 24"
      width="18"
      stroke="currentColor"
      strokeLinecap="round"
      strokeLinejoin="round"
      strokeWidth="1.8"
    >
      {paths[name]}
    </svg>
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

function formatRole(value: string): string {
  return value
    .replaceAll('_', ' ')
    .toLowerCase()
    .replace(/\b\w/g, (letter) => letter.toUpperCase());
}

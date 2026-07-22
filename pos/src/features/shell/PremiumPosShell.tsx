import type { ReactNode } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import { PosShell } from './PosShell';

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
            <span aria-hidden="true">▦</span>
            <strong>{t('newSale')}</strong>
          </button>
          <button onClick={() => focusPanel('.catalog-panel')} type="button">
            <span aria-hidden="true">⌕</span>
            <strong>{t('searchCatalog')}</strong>
          </button>
          <button onClick={() => focusPanel('.cart-panel')} type="button">
            <span aria-hidden="true">▤</span>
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

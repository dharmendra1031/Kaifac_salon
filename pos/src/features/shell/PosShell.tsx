import type { ReactNode } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import { PosSaleProvider, usePosSale } from '../sale/PosSaleProvider';

export function PosShell({
  languageControl,
  session,
  onLogout,
}: {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
}) {
  return (
    <PosSaleProvider branchId={session.user.defaultBranchId}>
      <PosWorkspace
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
      />
    </PosSaleProvider>
  );
}

function PosWorkspace({
  languageControl,
  session,
  onLogout,
}: {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
}) {
  const { t } = usePosLocale();
  const { draft, reset } = usePosSale();
  const hasDraftData = Boolean(
    draft.customer ||
    draft.services.length ||
    draft.products.length ||
    draft.payments.length ||
    draft.discountCode.trim() ||
    draft.notes.trim(),
  );
  const roleLabel = session.user.roles
    .map((role) => {
      switch (role.toUpperCase()) {
        case 'OWNER': return t('ownerRole');
        case 'ADMIN': return t('adminRole');
        case 'BRANCH_MANAGER': return t('branchManagerRole');
        case 'RECEPTIONIST': return t('receptionistRole');
        case 'EMPLOYEE': return t('employeeRole');
        default: return role.replaceAll('_', ' ');
      }
    })
    .join(' · ') || session.user.userType.replaceAll('_', ' ');

  function handleReset() {
    if (!hasDraftData || window.confirm(t('clearDraftConfirm'))) reset();
  }

  function handleLogout() {
    if (hasDraftData && !window.confirm(t('logoutDraftConfirm'))) return;
    onLogout();
  }

  return (
    <div className="pos-app">
      <header className="pos-header">
        <div>
          <p className="eyebrow">{t('appName')} POS</p>
          <h1>{t('newSale')}</h1>
          <span dir="ltr">{t('branchContext', { branchId: draft.branchId })}</span>
        </div>
        <div className="user-box">
          {languageControl}
          <strong>{session.user.fullName}</strong>
          <span>{roleLabel}</span>
          <button className="button-secondary" onClick={handleLogout} type="button">
            {t('logout')}
          </button>
        </div>
      </header>

      <main className="pos-grid">
        <section className="workspace-panel catalog-panel">
          <div className="panel-heading">
            <div>
              <p className="eyebrow">{t('customerCatalog')}</p>
              <h2>{t('buildSale')}</h2>
            </div>
            <div>
              <input
                aria-describedby="pos-search-deferred"
                aria-label={t('searchLabel')}
                disabled
                placeholder={t('searchPlaceholder')}
              />
              <small id="pos-search-deferred">{t('searchDeferred')}</small>
            </div>
          </div>

          <div className="boundary-grid">
            <BoundaryCard title={t('customer')} description={t('customerBoundary')} />
            <BoundaryCard title={t('services')} description={t('servicesBoundary')} />
            <BoundaryCard title={t('products')} description={t('productsBoundary')} />
            <BoundaryCard title={t('scanner')} description={t('scannerBoundary')} />
          </div>
        </section>

        <aside className="workspace-panel cart-panel">
          <div className="panel-heading">
            <div>
              <p className="eyebrow">{t('serverCart')}</p>
              <h2>{t('currentDraft')}</h2>
            </div>
            <button
              className="button-secondary"
              disabled={!hasDraftData}
              onClick={handleReset}
              type="button"
            >
              {t('clear')}
            </button>
          </div>

          <dl className="draft-stats">
            <div><dt>{t('customer')}</dt><dd>{draft.customer?.fullName ?? t('walkIn')}</dd></div>
            <div><dt>{t('serviceLines')}</dt><dd>{draft.services.length}</dd></div>
            <div><dt>{t('productLines')}</dt><dd>{draft.products.length}</dd></div>
            <div><dt>{t('payments')}</dt><dd>{draft.payments.length}</dd></div>
          </dl>

          <div className="notice">{t('trustedTotalsNotice')}</div>

          <button className="button-primary" disabled type="button">
            {t('completeAfterApi')}
          </button>
        </aside>
      </main>
    </div>
  );
}

function BoundaryCard({ title, description }: { title: string; description: string }) {
  const { t } = usePosLocale();
  return (
    <article className="boundary-card">
      <span className="status-dot" aria-hidden="true" />
      <h3>{title}</h3>
      <p>{description}</p>
      <small>{t('foundationReady')}</small>
    </article>
  );
}

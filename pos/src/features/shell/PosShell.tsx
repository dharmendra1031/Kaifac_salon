import type { PosSession } from '../../core/types';
import { PosSaleProvider, usePosSale } from '../sale/PosSaleProvider';

export function PosShell({
  session,
  onLogout,
}: {
  session: PosSession;
  onLogout: () => void;
}) {
  return (
    <PosSaleProvider branchId={session.user.defaultBranchId}>
      <PosWorkspace session={session} onLogout={onLogout} />
    </PosSaleProvider>
  );
}

function PosWorkspace({
  session,
  onLogout,
}: {
  session: PosSession;
  onLogout: () => void;
}) {
  const { draft, reset } = usePosSale();

  return (
    <div className="pos-app">
      <header className="pos-header">
        <div>
          <p className="eyebrow">Keifac Salon POS</p>
          <h1>New sale</h1>
          <span>Branch context: {draft.branchId}</span>
        </div>
        <div className="user-box">
          <strong>{session.user.fullName}</strong>
          <span>{session.user.roles.join(' · ') || session.user.userType}</span>
          <button className="button-secondary" onClick={onLogout} type="button">
            Log out
          </button>
        </div>
      </header>

      <main className="pos-grid">
        <section className="workspace-panel catalog-panel">
          <div className="panel-heading">
            <div>
              <p className="eyebrow">Customer and catalog</p>
              <h2>Build the sale</h2>
            </div>
            <input aria-label="Search customer, service or product" placeholder="Search or scan barcode" />
          </div>

          <div className="boundary-grid">
            <BoundaryCard title="Customer" description="Customer search and walk-in selection boundary." />
            <BoundaryCard title="Services" description="Service selection and employee assignment boundary." />
            <BoundaryCard title="Products" description="Product and barcode lookup boundary." />
            <BoundaryCard title="Scanner" description="Hardware adapter is isolated from React components." />
          </div>
        </section>

        <aside className="workspace-panel cart-panel">
          <div className="panel-heading">
            <div>
              <p className="eyebrow">Server-authoritative cart</p>
              <h2>Current draft</h2>
            </div>
            <button className="button-secondary" onClick={reset} type="button">
              Clear
            </button>
          </div>

          <dl className="draft-stats">
            <div><dt>Customer</dt><dd>{draft.customer?.fullName ?? 'Walk-in / not selected'}</dd></div>
            <div><dt>Service lines</dt><dd>{draft.services.length}</dd></div>
            <div><dt>Product lines</dt><dd>{draft.products.length}</dd></div>
            <div><dt>Payments</dt><dd>{draft.payments.length}</dd></div>
          </dl>

          <div className="notice">
            The browser does not finalize trusted totals. Price, tax, discount permission,
            stock, loyalty, packages, payment and commission will be validated by one backend transaction.
          </div>

          <button className="button-primary" disabled type="button">
            Complete sale after POS API
          </button>
        </aside>
      </main>
    </div>
  );
}

function BoundaryCard({ title, description }: { title: string; description: string }) {
  return (
    <article className="boundary-card">
      <span className="status-dot" aria-hidden="true" />
      <h3>{title}</h3>
      <p>{description}</p>
      <small>Foundation ready · business API deferred</small>
    </article>
  );
}

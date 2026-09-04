import type { PosSession, PosWorkspace } from '../../core/types';
import {
  BarcodeIcon,
  CartIcon,
  CustomerIcon,
  PauseIcon,
  PaymentIcon,
  SplitIcon,
} from '../../shared/components/PosIcons';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';

export interface PosSidebarProps {
  copy: CheckoutCopy;
  isOnline: boolean;
  mobileView: 'catalog' | 'cart';
  onCart: () => void;
  onCatalog: () => void;
  onNewCustomer: () => void;
  onOpenInvoices: () => void;
  onOpenTools: (tab: 'held' | 'barcode') => void;
  session: PosSession;
  workspace: PosWorkspace;
}

/** Left navigation, branch context aur cashier summary ka visual owner. */
export function PosSidebar({
  copy,
  isOnline,
  mobileView,
  onCart,
  onCatalog,
  onNewCustomer,
  onOpenInvoices,
  onOpenTools,
  session,
  workspace,
}: PosSidebarProps) {
  const canManageCustomers =
    session.user.permissions.includes('customers.view') &&
    session.user.permissions.includes('customers.manage');
  const cashierInitials = session.user.fullName
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0])
    .join('')
    .toUpperCase();

  return (
    <aside className="figma-pos-rail" aria-label={copy.posNavigation}>
      <div className="figma-pos-rail__brand">
        <span aria-hidden="true">K</span>
        <div>
          <strong>SALON POS</strong>
          <small>{workspace.branch.code}</small>
        </div>
      </div>

      <div className="figma-pos-rail__branch">
        <strong>{workspace.branch.name}</strong>
        <small>{workspace.branch.todayLocalDate}</small>
      </div>

      <nav>
        <button
          aria-current={mobileView === 'catalog' ? 'page' : undefined}
          className={mobileView === 'catalog' ? 'is-active' : undefined}
          onClick={onCatalog}
          type="button"
        >
          <PaymentIcon />
          <span>{copy.checkout}</span>
        </button>
        <button
          aria-current={mobileView === 'cart' ? 'page' : undefined}
          className={`pos-sidebar__mobile-cart ${mobileView === 'cart' ? 'is-active' : ''}`}
          onClick={onCart}
          type="button"
        >
          <CartIcon />
          <span>{copy.cart}</span>
        </button>
        <button onClick={onOpenInvoices} type="button">
          <SplitIcon />
          <span>{copy.invoices}</span>
        </button>
        <button onClick={() => onOpenTools('held')} type="button">
          <PauseIcon />
          <span>{copy.holdBill}</span>
        </button>
        <button onClick={() => onOpenTools('barcode')} type="button">
          <BarcodeIcon />
          <span>{copy.barcode}</span>
        </button>
        {canManageCustomers && (
          <button className="pos-sidebar__customers" onClick={onNewCustomer} type="button">
            <CustomerIcon />
            <span>{copy.customers}</span>
          </button>
        )}
      </nav>

      <div className="figma-pos-rail__shift">
        <small>{copy.currentShift}</small>
        <strong>{workspace.branch.todayLocalDate}</strong>
        <span>
          {workspace.branch.code} · {workspace.branch.currencyCode}
        </span>
      </div>

      <div className="figma-pos-rail__user">
        <span>{cashierInitials || 'K'}</span>
        <div>
          <strong>{session.user.fullName}</strong>
          <small>
            {copy.cashier} · {isOnline ? copy.online : copy.offline}
          </small>
        </div>
      </div>
    </aside>
  );
}

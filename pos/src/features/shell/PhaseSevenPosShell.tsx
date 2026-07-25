import { useEffect, useState, type ReactNode } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import logoUrl from '../../assets/logo.png';
import { PhaseSixPosShell } from './PhaseSixPosShell';

type MobileView = 'catalog' | 'cart';
type UiSummary = {
  hasQuote: boolean;
  lineCount: number;
  paymentCount: number;
};

const copy = {
  en: {
    customer: 'Customer',
    items: 'Items',
    payment: 'Payment',
    catalog: 'Catalog',
    cart: 'Cart',
    invoices: 'Invoices',
    tools: 'Tools',
    splitPayment: 'Split payment',
    simplePayment: 'Simple payment',
  },
  ar: {
    customer: 'العميل',
    items: 'العناصر',
    payment: 'الدفع',
    catalog: 'الكتالوج',
    cart: 'السلة',
    invoices: 'الفواتير',
    tools: 'الأدوات',
    splitPayment: 'تقسيم الدفع',
    simplePayment: 'دفع بسيط',
  },
} as const;

export function PhaseSevenPosShell({
  languageControl,
  session,
  onLogout,
  onSwitchBranch,
}: {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
  onSwitchBranch: (branchId: string) => Promise<void>;
}) {
  const { locale } = usePosLocale();
  const labels = copy[locale];
  const [mobileView, setMobileView] = useState<MobileView>('catalog');
  const [splitPaymentOpen, setSplitPaymentOpen] = useState(false);
  const [summary, setSummary] = useState<UiSummary>({
    hasQuote: false,
    lineCount: 0,
    paymentCount: 0,
  });

  useEffect(() => {
    document.documentElement.dataset.posMobileView = mobileView;
    return () => {
      delete document.documentElement.dataset.posMobileView;
    };
  }, [mobileView]);

  useEffect(() => {
    function syncSummary() {
      const next: UiSummary = {
        hasQuote: Boolean(document.querySelector('.phase-three-quote')),
        lineCount: document.querySelectorAll('.phase-three-line').length,
        paymentCount: document.querySelectorAll('.split-payment-row').length,
      };
      setSummary((current) => (
        current.hasQuote === next.hasQuote &&
        current.lineCount === next.lineCount &&
        current.paymentCount === next.paymentCount
          ? current
          : next
      ));
      if (next.paymentCount > 1) setSplitPaymentOpen(true);
    }

    const scheduleSync = () => window.setTimeout(syncSummary, 0);
    const observer = new MutationObserver(scheduleSync);
    observer.observe(document.body, { childList: true, subtree: true });
    document.addEventListener('input', scheduleSync, true);
    document.addEventListener('change', scheduleSync, true);
    document.addEventListener('click', scheduleSync, true);
    syncSummary();

    return () => {
      observer.disconnect();
      document.removeEventListener('input', scheduleSync, true);
      document.removeEventListener('change', scheduleSync, true);
      document.removeEventListener('click', scheduleSync, true);
    };
  }, []);

  function focus(selector: string, view: MobileView, block: ScrollLogicalPosition = 'center') {
    setMobileView(view);
    window.setTimeout(() => {
      const target = document.querySelector<HTMLElement>(selector);
      target?.focus();
      target?.scrollIntoView({ behavior: 'smooth', block });
    }, 0);
  }

  function openLauncher(selector: string) {
    document.querySelector<HTMLButtonElement>(selector)?.click();
  }

  function selectCatalogFilter(index: number) {
    setMobileView('catalog');
    window.setTimeout(() => {
      const button = document.querySelectorAll<HTMLButtonElement>('.filter-row button')[index];
      button?.click();
      button?.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    }, 0);
  }

  function guardedLogout() {
    document.querySelector<HTMLButtonElement>('.pos-header .button-secondary')?.click();
  }

  return (
    <div className={`phase-seven-shell ${splitPaymentOpen ? 'is-split-payment-open' : ''}`}>
      <img className="pos-mobile-logo" src={logoUrl} alt="Keifac" />
      <aside className="pos-modern-rail" aria-label="Primary navigation">
        <div className="pos-modern-brand">
          <img src={logoUrl} alt="Keifac" />
        </div>
        <nav>
          <RailButton active icon={<CheckoutIcon />} label="Checkout" onClick={() => selectCatalogFilter(0)} />
          <RailButton icon={<CalendarIcon />} label="Appointments" onClick={() => focus('.sale-context-panel select', 'cart')} />
          <RailButton icon={<CustomerIcon />} label="Clients" onClick={() => focus('.customer-search-field input:not(:disabled)', 'cart')} />
          <RailButton icon={<ScissorsIcon />} label="Services" onClick={() => selectCatalogFilter(1)} />
          <RailButton icon={<ProductIcon />} label="Products" onClick={() => selectCatalogFilter(2)} />
          <RailButton badge={summary.lineCount || undefined} icon={<ReceiptIcon />} label="Invoices" onClick={() => openLauncher('.phase-four-launcher')} />
          <RailButton icon={<ToolsIcon />} label="Tools" onClick={() => openLauncher('.phase-five-launcher')} />
        </nav>
        <button className="pos-modern-logout" onClick={guardedLogout} title="Log out" type="button">
          <LogoutIcon />
          <span>Logout</span>
        </button>
      </aside>

      <div className="pos-modern-stage">
        <PhaseSixPosShell
          languageControl={languageControl}
          session={session}
          onLogout={onLogout}
          onSwitchBranch={onSwitchBranch}
        />
      </div>

      <nav className="pos-ux-flowbar" aria-label="POS workflow">
        {summary.hasQuote && (
          <button
            aria-pressed={splitPaymentOpen}
            onClick={() => setSplitPaymentOpen((current) => !current)}
            type="button"
          >
            <SplitIcon />
            <span>{splitPaymentOpen ? labels.simplePayment : labels.splitPayment}</span>
          </button>
        )}
      </nav>

      <nav className="pos-mobile-switcher" aria-label="POS mobile view">
        <button
          aria-current={mobileView === 'catalog' ? 'page' : undefined}
          onClick={() => setMobileView('catalog')}
          type="button"
        >
          <SearchIcon />
          <span>{labels.catalog}</span>
        </button>
        <button
          aria-current={mobileView === 'cart' ? 'page' : undefined}
          onClick={() => setMobileView('cart')}
          type="button"
        >
          <CartIcon />
          <span>{labels.cart}</span>
          {summary.lineCount > 0 && <small>{summary.lineCount}</small>}
        </button>
      </nav>
    </div>
  );
}

function RailButton({ active, badge, icon, label, onClick }: { active?: boolean; badge?: number; icon: ReactNode; label: string; onClick: () => void }) {
  return (
    <button aria-current={active ? 'page' : undefined} onClick={onClick} title={label} type="button">
      {icon}<span>{label}</span>{badge ? <small>{badge}</small> : null}
    </button>
  );
}

function SearchIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><circle cx="11" cy="11" r="6" /><path d="m16 16 4 4" /></svg>;
}
function CartIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M4 5h2l2 10h9l2-7H7" /><circle cx="10" cy="19" r="1" /><circle cx="17" cy="19" r="1" /></svg>;
}
function ReceiptIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M6 3h12v18l-3-2-3 2-3-2-3 2Z" /><path d="M9 8h6M9 12h6" /></svg>;
}
function ToolsIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><circle cx="12" cy="12" r="3" /><path d="M12 3v2M12 19v2M3 12h2M19 12h2M5.6 5.6 7 7M17 17l1.4 1.4M18.4 5.6 17 7M7 17l-1.4 1.4" /></svg>;
}
function SplitIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M6 5v4c0 2 1 3 3 3h6c2 0 3 1 3 3v4" /><path d="m15 16 3 3 3-3M18 5v3" /></svg>;
}
function CheckoutIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M6 8h12l-1 12H7L6 8Z" /><path d="M9 9V6a3 3 0 0 1 6 0v3" /></svg>;
}
function CalendarIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><rect x="3" y="5" width="18" height="16" rx="2" /><path d="M8 3v4M16 3v4M3 10h18" /></svg>;
}
function CustomerIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><circle cx="12" cy="8" r="4" /><path d="M4 21c.6-4.2 3.2-6 8-6s7.4 1.8 8 6" /></svg>;
}
function ScissorsIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><circle cx="6" cy="7" r="3" /><circle cx="6" cy="17" r="3" /><path d="m8.5 8.5 11 7.5M8.5 15.5l11-7.5" /></svg>;
}
function ProductIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M9 3h6v4l2 3v11H7V10l2-3V3Z" /><path d="M9 7h6M10 13h4" /></svg>;
}
function LogoutIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M10 4H5v16h5M14 8l4 4-4 4M8 12h10" /></svg>;
}

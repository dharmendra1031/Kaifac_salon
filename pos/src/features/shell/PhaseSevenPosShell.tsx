import { useEffect, useState, type ReactNode } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import { PhaseSixPosShell } from './PhaseSixPosShell';

type MobileView = 'catalog' | 'cart';
type UiSummary = {
  hasCustomer: boolean;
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
    hasCustomer: false,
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
      const guestName = document.querySelector<HTMLInputElement>('.guest-form input')?.value.trim() ?? '';
      const next: UiSummary = {
        hasCustomer: Boolean(document.querySelector('.selected-customer-card') || guestName),
        hasQuote: Boolean(document.querySelector('.phase-three-quote')),
        lineCount: document.querySelectorAll('.phase-three-line').length,
        paymentCount: document.querySelectorAll('.split-payment-row').length,
      };
      setSummary((current) => (
        current.hasCustomer === next.hasCustomer &&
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

  const activeStep = summary.hasQuote ? 3 : summary.lineCount > 0 ? 2 : 1;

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

  return (
    <div className={`phase-seven-shell ${splitPaymentOpen ? 'is-split-payment-open' : ''}`}>
      <PhaseSixPosShell
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onSwitchBranch={onSwitchBranch}
      />

      <nav className="pos-ux-flowbar" aria-label="POS workflow">
        <div className="pos-ux-steps">
          <button
            className={stepClass(1, activeStep, summary.hasCustomer)}
            onClick={() => focus('.customer-search-field input:not(:disabled), .guest-form input:not(:disabled)', 'cart')}
            type="button"
          >
            <span>1</span>
            <strong>{labels.customer}</strong>
          </button>
          <button
            className={stepClass(2, activeStep, summary.lineCount > 0)}
            onClick={() => focus('.catalog-search input', 'catalog')}
            type="button"
          >
            <span>2</span>
            <strong>{labels.items}</strong>
            {summary.lineCount > 0 && <small>{summary.lineCount}</small>}
          </button>
          <button
            className={stepClass(3, activeStep, summary.hasQuote)}
            onClick={() => focus('.phase-three-quote, .cart-calculate', 'cart', 'end')}
            type="button"
          >
            <span>3</span>
            <strong>{labels.payment}</strong>
          </button>
        </div>

        <div className="pos-ux-actions">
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
          <button onClick={() => openLauncher('.phase-four-launcher')} type="button">
            <ReceiptIcon />
            <span>{labels.invoices}</span>
          </button>
          <button onClick={() => openLauncher('.phase-five-launcher')} type="button">
            <ToolsIcon />
            <span>{labels.tools}</span>
          </button>
        </div>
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

function stepClass(step: number, activeStep: number, complete: boolean): string {
  return [
    'pos-ux-step',
    activeStep === step ? 'is-active' : '',
    complete && activeStep !== step ? 'is-complete' : '',
  ].filter(Boolean).join(' ');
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

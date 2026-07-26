import { useEffect, useRef, useState, type ReactNode } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import logoUrl from '../../assets/logo.png';
import { PhaseSixPosShell } from './PhaseSixPosShell';

type MobileView = 'catalog' | 'cart';
type PaymentOption = { label: string; value: string };
type UiSummary = {
  appointment: string;
  customer: string;
  discount: string;
  hasQuote: boolean;
  lineCount: number;
  paymentCount: number;
  reviewOpen: boolean;
  subtotal: string;
  tax: string;
  total: string;
};

const copy = {
  en: {
    catalog: 'Catalog',
    cart: 'Cart',
    change: 'Change',
    close: 'Close',
    collectPayment: 'Collect payment',
    currentBill: 'Current bill',
    invoices: 'Invoices',
    moreOptions: 'More options',
    noAppointment: 'No appointment',
    payNow: 'Pay now',
    searchPlaceholder: 'Search services, products, memberships or packages',
    simplePayment: 'Simple payment',
    splitPayment: 'Split payment',
    tools: 'Tools',
    walkIn: 'Walk-in customer',
  },
  ar: {
    catalog: 'الكتالوج',
    cart: 'السلة',
    change: 'تغيير',
    close: 'إغلاق',
    collectPayment: 'تحصيل الدفع',
    currentBill: 'الفاتورة الحالية',
    invoices: 'الفواتير',
    moreOptions: 'خيارات إضافية',
    noAppointment: 'بدون موعد',
    payNow: 'ادفع الآن',
    searchPlaceholder: 'ابحث عن خدمة أو منتج أو عضوية أو باقة',
    simplePayment: 'دفع بسيط',
    splitPayment: 'تقسيم الدفع',
    tools: 'الأدوات',
    walkIn: 'عميل عابر',
  },
} as const;

const emptySummary: UiSummary = {
  appointment: '',
  customer: '',
  discount: '',
  hasQuote: false,
  lineCount: 0,
  paymentCount: 0,
  reviewOpen: false,
  subtotal: '',
  tax: '',
  total: '',
};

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
  const autoQuoteSignatureRef = useRef('');
  const [catalogSearch, setCatalogSearch] = useState('');
  const [customerPanelOpen, setCustomerPanelOpen] = useState(false);
  const [mobileView, setMobileView] = useState<MobileView>('catalog');
  const [paymentOpen, setPaymentOpen] = useState(false);
  const [paymentMethods, setPaymentMethods] = useState<PaymentOption[]>([]);
  const [selectedPaymentMethod, setSelectedPaymentMethod] = useState('');
  const [splitPaymentOpen, setSplitPaymentOpen] = useState(false);
  const [summary, setSummary] = useState<UiSummary>(emptySummary);

  useEffect(() => {
    document.documentElement.dataset.posMobileView = mobileView;
    return () => {
      delete document.documentElement.dataset.posMobileView;
    };
  }, [mobileView]);

  useEffect(() => {
    let syncTimer = 0;
    let quoteTimer = 0;

    function syncUi() {
      const cartLines = [...document.querySelectorAll<HTMLElement>('.phase-three-line')];
      const quote = document.querySelector<HTMLElement>('.phase-three-quote');
      const totals = [...document.querySelectorAll<HTMLElement>('.phase-three-quote .draft-stats > div dd')]
        .map((item) => item.textContent?.trim() ?? '');
      const selectedCustomer = document.querySelector<HTMLElement>('.selected-customer-card strong')
        ?.textContent?.trim();
      const guestInput = document.querySelector<HTMLInputElement>('.guest-form input');
      const appointmentSelect = document.querySelector<HTMLSelectElement>('.sale-context-panel select');
      const firstPaymentSelect = document.querySelector<HTMLSelectElement>('.split-payment-row select');
      const catalogInput = document.querySelector<HTMLInputElement>('.catalog-search input');
      const lineCount = cartLines.length;

      if (lineCount > 0 && !selectedCustomer && guestInput && !guestInput.disabled && !guestInput.value.trim()) {
        setNativeValue(guestInput, labels.walkIn);
        guestInput.dispatchEvent(new Event('input', { bubbles: true }));
      }

      const nextPaymentMethods = firstPaymentSelect
        ? [...firstPaymentSelect.options].map((option) => ({ label: option.text, value: option.value }))
        : [];
      const appointmentText = appointmentSelect?.selectedOptions[0]?.text?.trim() ?? '';
      const nextSummary: UiSummary = {
        appointment: appointmentText && appointmentSelect?.value ? appointmentText : labels.noAppointment,
        customer: selectedCustomer || guestInput?.value.trim() || labels.walkIn,
        discount: totals[1] ?? '',
        hasQuote: Boolean(quote),
        lineCount,
        paymentCount: document.querySelectorAll('.split-payment-row').length,
        reviewOpen: Boolean(document.querySelector('.payment-confirmation')),
        subtotal: totals[0] ?? '',
        tax: totals[2] ?? '',
        total: totals[4] ?? '',
      };

      setSummary((current) => summariesEqual(current, nextSummary) ? current : nextSummary);
      setPaymentMethods((current) => paymentOptionsEqual(current, nextPaymentMethods) ? current : nextPaymentMethods);
      setSelectedPaymentMethod(firstPaymentSelect?.value ?? '');
      setCatalogSearch((current) => catalogInput && current !== catalogInput.value ? catalogInput.value : current);

      if (!quote) {
        setPaymentOpen(false);
        setSplitPaymentOpen(false);
      } else if (nextSummary.paymentCount > 1) {
        setSplitPaymentOpen(true);
      }

      const quoteSignature = readQuoteSignature();
      const calculateButton = document.querySelector<HTMLButtonElement>('.cart-calculate');
      if (
        lineCount > 0 &&
        !quote &&
        calculateButton &&
        !calculateButton.disabled &&
        quoteSignature &&
        quoteSignature !== autoQuoteSignatureRef.current
      ) {
        autoQuoteSignatureRef.current = quoteSignature;
        window.clearTimeout(quoteTimer);
        quoteTimer = window.setTimeout(() => calculateButton.click(), 420);
      } else if (quote && quoteSignature) {
        autoQuoteSignatureRef.current = quoteSignature;
      }
    }

    const scheduleSync = () => {
      window.clearTimeout(syncTimer);
      syncTimer = window.setTimeout(syncUi, 0);
    };
    const observer = new MutationObserver(scheduleSync);
    observer.observe(document.body, { childList: true, subtree: true });
    document.addEventListener('input', scheduleSync, true);
    document.addEventListener('change', scheduleSync, true);
    document.addEventListener('click', scheduleSync, true);
    syncUi();

    return () => {
      observer.disconnect();
      window.clearTimeout(syncTimer);
      window.clearTimeout(quoteTimer);
      document.removeEventListener('input', scheduleSync, true);
      document.removeEventListener('change', scheduleSync, true);
      document.removeEventListener('click', scheduleSync, true);
    };
  }, [labels.noAppointment, labels.walkIn]);

  function updateCatalogSearch(value: string) {
    setCatalogSearch(value);
    setMobileView('catalog');
    const input = document.querySelector<HTMLInputElement>('.catalog-search input');
    if (!input) return;
    setNativeValue(input, value);
    input.dispatchEvent(new Event('input', { bubbles: true }));
  }

  function openLauncher(selector: string) {
    document.querySelector<HTMLButtonElement>(selector)?.click();
  }

  function openCustomerPanel() {
    setMobileView('cart');
    setCustomerPanelOpen((current) => !current);
    window.setTimeout(() => {
      document.querySelector<HTMLInputElement>('.customer-search-field input:not(:disabled)')?.focus();
    }, 0);
  }

  function toggleMoreOptions() {
    const details = document.querySelector<HTMLDetailsElement>('.cart-options');
    details?.querySelector<HTMLElement>('summary')?.click();
  }

  function openPayment() {
    if (!summary.hasQuote) return;
    setMobileView('cart');
    setPaymentOpen(true);
  }

  function choosePaymentMethod(value: string) {
    const select = document.querySelector<HTMLSelectElement>('.split-payment-row select');
    if (!select) return;
    setNativeValue(select, value);
    select.dispatchEvent(new Event('change', { bubbles: true }));
    setSelectedPaymentMethod(value);
  }

  function toggleSplitPayment() {
    if (!splitPaymentOpen) {
      document.querySelector<HTMLButtonElement>('.split-payment-heading .button-secondary')?.click();
      setSplitPaymentOpen(true);
      return;
    }

    const rows = [...document.querySelectorAll<HTMLElement>('.split-payment-row')];
    rows.slice(1).reverse().forEach((row) => {
      row.querySelector<HTMLButtonElement>('.cart-line__remove:not(:disabled)')?.click();
    });
    window.setTimeout(() => {
      document.querySelector<HTMLButtonElement>('.split-payment-row .payment-amount-control .button-secondary')?.click();
    }, 0);
    setSplitPaymentOpen(false);
  }

  return (
    <div className={[
      'phase-seven-shell',
      customerPanelOpen ? 'is-customer-panel-open' : '',
      paymentOpen ? 'is-payment-open' : '',
      splitPaymentOpen ? 'is-split-payment-open' : '',
    ].filter(Boolean).join(' ')}>
      <div className="pos-modern-topbar">
        <div className="pos-modern-topbar__brand">
          <img src={logoUrl} alt="Keifac" />
          <div><strong>Kaifac POS</strong><small>{labels.currentBill}</small></div>
        </div>
        <label className="pos-modern-global-search">
          <SearchIcon />
          <input
            aria-label={labels.searchPlaceholder}
            onChange={(event) => updateCatalogSearch(event.target.value)}
            placeholder={labels.searchPlaceholder}
            value={catalogSearch}
          />
          {catalogSearch && <button aria-label={labels.close} onClick={() => updateCatalogSearch('')} type="button">×</button>}
          <kbd>Ctrl K</kbd>
        </label>
        <nav className="pos-modern-topbar__actions">
          <button onClick={() => openLauncher('.phase-four-launcher')} type="button"><ReceiptIcon /><span>{labels.invoices}</span></button>
          <button onClick={() => openLauncher('.phase-five-launcher')} type="button"><ToolsIcon /><span>{labels.tools}</span></button>
        </nav>
      </div>

      <div className="pos-modern-stage">
        <PhaseSixPosShell
          languageControl={languageControl}
          session={session}
          onLogout={onLogout}
          onSwitchBranch={onSwitchBranch}
        />
      </div>

      <section className="pos-modern-customerbar" aria-label={labels.currentBill}>
        <span className="pos-modern-customerbar__icon"><CustomerIcon /></span>
        <div>
          <strong>{summary.customer || labels.walkIn}</strong>
          <small>{summary.appointment || labels.noAppointment}</small>
        </div>
        <button onClick={openCustomerPanel} type="button">{customerPanelOpen ? labels.close : labels.change}</button>
      </section>

      {summary.lineCount === 0 && (
        <div className="pos-modern-empty-actions">
          <CartIcon />
          <strong>{labels.currentBill}</strong>
          <button onClick={() => setMobileView('catalog')} type="button">{labels.catalog}</button>
        </div>
      )}

      <section className="pos-sticky-checkout" aria-label={labels.currentBill}>
        <button className="pos-sticky-checkout__more" disabled={summary.lineCount === 0} onClick={toggleMoreOptions} type="button">
          <PlusIcon /><span>{labels.moreOptions}</span>
        </button>
        <dl>
          <div><dt>Subtotal</dt><dd>{summary.subtotal || '—'}</dd></div>
          <div><dt>Discount</dt><dd>{summary.discount || '—'}</dd></div>
          <div><dt>Tax</dt><dd>{summary.tax || '—'}</dd></div>
          <div><dt>Total</dt><dd>{summary.total || '—'}</dd></div>
        </dl>
        <button className="pos-sticky-checkout__pay" disabled={!summary.hasQuote} onClick={openPayment} type="button">
          <span>{labels.payNow}</span><strong>{summary.total}</strong><ArrowIcon />
        </button>
      </section>

      {paymentOpen && (
        <>
          <button className="pos-payment-backdrop" aria-label={labels.close} onClick={() => setPaymentOpen(false)} type="button" />
          <header className="pos-payment-toolbar">
            <div><small>{labels.collectPayment}</small><strong>{summary.total}</strong></div>
            <div className="pos-payment-methods">
              {paymentMethods.map((method) => (
                <button
                  aria-pressed={selectedPaymentMethod === method.value}
                  key={method.value}
                  onClick={() => choosePaymentMethod(method.value)}
                  type="button"
                >
                  <PaymentIcon /><span>{method.label}</span>
                </button>
              ))}
            </div>
            <button className="pos-payment-split" onClick={toggleSplitPayment} type="button">
              <SplitIcon /><span>{splitPaymentOpen ? labels.simplePayment : labels.splitPayment}</span>
            </button>
            <button className="pos-payment-close" aria-label={labels.close} onClick={() => setPaymentOpen(false)} type="button">×</button>
          </header>
        </>
      )}

      <nav className="pos-mobile-switcher" aria-label="POS mobile view">
        <button aria-current={mobileView === 'catalog' ? 'page' : undefined} onClick={() => setMobileView('catalog')} type="button">
          <SearchIcon /><span>{labels.catalog}</span>
        </button>
        <button aria-current={mobileView === 'cart' ? 'page' : undefined} onClick={() => setMobileView('cart')} type="button">
          <CartIcon /><span>{labels.cart}</span>{summary.lineCount > 0 && <small>{summary.lineCount}</small>}
        </button>
      </nav>
    </div>
  );
}

function readQuoteSignature(): string {
  const scope = document.querySelector<HTMLElement>('.phase-three-cart');
  if (!scope) return '';
  const values = [...scope.querySelectorAll<HTMLInputElement | HTMLSelectElement>('input, select')]
    .filter((element) => !element.closest('.phase-three-quote'))
    .map((element) => `${element.name}:${element.value}`);
  const lines = [...scope.querySelectorAll<HTMLElement>('.phase-three-line')]
    .map((line) => line.textContent?.replace(/\s+/g, ' ').trim() ?? '');
  return [...lines, ...values].join('|');
}

function setNativeValue(element: HTMLInputElement | HTMLSelectElement, value: string) {
  const prototype = element instanceof HTMLInputElement
    ? HTMLInputElement.prototype
    : HTMLSelectElement.prototype;
  const setter = Object.getOwnPropertyDescriptor(prototype, 'value')?.set;
  setter?.call(element, value);
}

function summariesEqual(left: UiSummary, right: UiSummary): boolean {
  return Object.keys(left).every((key) => left[key as keyof UiSummary] === right[key as keyof UiSummary]);
}

function paymentOptionsEqual(left: PaymentOption[], right: PaymentOption[]): boolean {
  return left.length === right.length && left.every((item, index) => (
    item.label === right[index]?.label && item.value === right[index]?.value
  ));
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
function CustomerIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><circle cx="12" cy="8" r="4" /><path d="M4 21c.6-4.2 3.2-6 8-6s7.4 1.8 8 6" /></svg>;
}
function PlusIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M12 5v14M5 12h14" /></svg>;
}
function ArrowIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><path d="M5 12h14M14 7l5 5-5 5" /></svg>;
}
function PaymentIcon() {
  return <svg aria-hidden="true" viewBox="0 0 24 24"><rect x="3" y="5" width="18" height="14" rx="2" /><path d="M3 10h18M7 15h3" /></svg>;
}

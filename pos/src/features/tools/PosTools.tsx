import { useEffect, useRef, useState } from 'react';
import { posToolsTranslations } from '../../core/i18n';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import type { PosOpenRequest, PosToolTab } from '../../shared/types/posOperations';
import { BarcodePanel } from '../barcode/BarcodePanel';
import { useBarcode } from '../barcode/useBarcode';
import { CustomerBenefitsPanel } from '../customer-benefits/CustomerBenefitsPanel';
import { useCustomerBenefits } from '../customer-benefits/useCustomerBenefits';
import { HeldBillsPanel } from '../held-bills/HeldBillsPanel';
import { useHeldBills } from '../held-bills/useHeldBills';
import { RegisterPanel } from '../register/RegisterPanel';
import { useRegister } from '../register/useRegister';

export function PosTools({
  openRequest,
  session,
}: {
  openRequest?: PosOpenRequest<PosToolTab> | null;
  session: PosSession;
}) {
  const { locale } = usePosLocale();
  const copy = posToolsTranslations[locale];
  const branchId = session.user.currentBranchId || session.user.defaultBranchId;
  const [isOpen, setIsOpen] = useState(false);
  const [activeTab, setActiveTab] = useState<PosToolTab>('held');
  const launcherRef = useRef<HTMLButtonElement>(null);
  const overlayRef = useRef<HTMLDivElement>(null);
  const closeButtonRef = useRef<HTMLButtonElement>(null);
  const activeTabRef = useRef<PosToolTab>(activeTab);
  activeTabRef.current = activeTab;

  const heldBills = useHeldBills(session, branchId, copy);
  const barcode = useBarcode(session, branchId, locale, copy);
  const benefits = useCustomerBenefits({
    branchId,
    copy,
    enabled: isOpen && activeTab === 'benefits',
    session,
  });
  const register = useRegister({
    active: isOpen && activeTab === 'register',
    branchId,
    session,
  });

  useEffect(() => {
    setIsOpen(false);
    setActiveTab('held');
  }, [branchId]);

  useEffect(() => {
    const handleShortcut = (event: KeyboardEvent) => {
      if (!(event.ctrlKey || event.metaKey) || event.key.toLowerCase() !== 'b') return;
      event.preventDefault();
      openTools('barcode');
    };
    window.addEventListener('keydown', handleShortcut);
    return () => window.removeEventListener('keydown', handleShortcut);
  }, []);

  useEffect(() => {
    if (openRequest) openTools(openRequest.target);
  }, [openRequest?.sequence]);

  useEffect(() => {
    if (!isOpen) return;

    const previouslyFocused =
      document.activeElement instanceof HTMLElement ? document.activeElement : launcherRef.current;
    const previousBodyOverflow = document.body.style.overflow;
    const focusFrame = window.requestAnimationFrame(() => {
      if (activeTabRef.current === 'barcode') barcode.focus();
      else closeButtonRef.current?.focus();
    });

    const handleDialogKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        event.stopPropagation();
        setIsOpen(false);
        return;
      }
      if (event.key !== 'Tab') return;

      const focusable = focusableElements(overlayRef.current);
      if (focusable.length === 0) {
        event.preventDefault();
        overlayRef.current?.focus();
        return;
      }
      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (
        event.shiftKey &&
        (document.activeElement === first || !overlayRef.current?.contains(document.activeElement))
      ) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };

    document.body.style.overflow = 'hidden';
    document.addEventListener('keydown', handleDialogKeyDown);
    return () => {
      window.cancelAnimationFrame(focusFrame);
      document.removeEventListener('keydown', handleDialogKeyDown);
      document.body.style.overflow = previousBodyOverflow;
      window.setTimeout(() => {
        if (previouslyFocused?.isConnected) previouslyFocused.focus();
        else launcherRef.current?.focus();
      }, 0);
    };
  }, [isOpen]);

  function openTools(tab: PosToolTab) {
    setActiveTab(tab);
    setIsOpen(true);
    if (tab === 'barcode') barcode.focus();
  }

  const activeError =
    activeTab === 'held'
      ? heldBills.error
      : activeTab === 'barcode'
        ? barcode.error
        : activeTab === 'benefits'
          ? benefits.error
          : register.error;
  const activeNotice =
    activeTab === 'held'
      ? heldBills.notice
      : activeTab === 'barcode'
        ? barcode.notice
        : activeTab === 'register'
          ? register.notice
          : null;
  const toolsLauncherLabel =
    heldBills.heldBills.length > 0
      ? `${copy.tools}. ${heldBills.heldBills.length} ${copy.heldBills}.`
      : copy.tools;

  return (
    <div className="pos-tools-shell">
      <button
        aria-controls="pos-tools-dialog"
        aria-expanded={isOpen}
        aria-haspopup="dialog"
        aria-label={toolsLauncherLabel}
        className="pos-tools-launcher"
        onClick={() => openTools('held')}
        ref={launcherRef}
        title={toolsLauncherLabel}
        type="button"
      >
        <svg aria-hidden="true" focusable="false" viewBox="0 0 24 24" width="20" height="20">
          <path
            d="M4 7h9M17 7h3M4 17h3M11 17h9M13 4v6M7 14v6"
            fill="none"
            stroke="currentColor"
            strokeLinecap="round"
            strokeWidth="1.8"
          />
          <circle cx="15" cy="7" r="2" fill="none" stroke="currentColor" strokeWidth="1.8" />
          <circle cx="9" cy="17" r="2" fill="none" stroke="currentColor" strokeWidth="1.8" />
        </svg>
        {copy.tools}
        {heldBills.heldBills.length > 0 && (
          <span aria-hidden="true">{heldBills.heldBills.length}</span>
        )}
      </button>

      {isOpen && (
        <div
          aria-label={copy.tools}
          aria-modal="true"
          className="pos-tools-overlay"
          id="pos-tools-dialog"
          onMouseDown={(event) => {
            if (event.target === event.currentTarget) setIsOpen(false);
          }}
          ref={overlayRef}
          role="dialog"
          tabIndex={-1}
        >
          <section className="pos-tools-workspace">
            <header className="pos-tools-header">
              <div>
                <small>
                  {session.user.branches.find((branch) => branch.branchId === branchId)?.name}
                </small>
                <h2>{copy.tools}</h2>
              </div>
              <button
                className="button-secondary"
                onClick={() => setIsOpen(false)}
                ref={closeButtonRef}
                type="button"
              >
                {copy.close}
              </button>
            </header>

            <nav className="pos-tools-tabs" aria-label={copy.tools}>
              <ToolTab
                active={activeTab === 'held'}
                label={copy.heldBills}
                onClick={() => setActiveTab('held')}
                count={heldBills.heldBills.length}
              />
              <ToolTab
                active={activeTab === 'barcode'}
                label={copy.barcode}
                onClick={() => {
                  setActiveTab('barcode');
                  barcode.focus();
                }}
                shortcut={copy.shortcut}
              />
              <ToolTab
                active={activeTab === 'benefits'}
                label={copy.benefits}
                onClick={() => setActiveTab('benefits')}
              />
              <ToolTab
                active={activeTab === 'register'}
                label="Cash register"
                onClick={() => setActiveTab('register')}
              />
            </nav>

            {activeError && (
              <div className="global-alert" role="alert">
                {activeError}
              </div>
            )}
            {activeNotice && (
              <div className="pos-tools-notice" role="status">
                {activeNotice}
              </div>
            )}

            <div className="pos-tools-content">
              {activeTab === 'held' && (
                <HeldBillsPanel
                  activeDraft={heldBills.activeDraft}
                  copy={copy}
                  heldBills={heldBills.heldBills}
                  holdLabel={heldBills.holdLabel}
                  locale={locale}
                  onDelete={heldBills.deleteHeldBill}
                  onHold={heldBills.holdCurrentBill}
                  onHoldLabelChange={heldBills.setHoldLabel}
                  onRestore={(bill) => {
                    const restored = heldBills.restoreHeldBill(bill);
                    if (restored) setIsOpen(false);
                    return restored;
                  }}
                />
              )}
              {activeTab === 'barcode' && (
                <BarcodePanel
                  copy={copy}
                  inputRef={barcode.inputRef}
                  isScanning={barcode.isScanning}
                  locale={locale}
                  matches={barcode.matches}
                  onAddItem={barcode.addItem}
                  onSubmit={() => void barcode.submit()}
                  onValueChange={barcode.setValue}
                  value={barcode.value}
                />
              )}
              {activeTab === 'benefits' && (
                <CustomerBenefitsPanel
                  benefits={benefits.benefits}
                  copy={copy}
                  isLoading={benefits.isLoading}
                  isSearching={benefits.isSearching}
                  locale={locale}
                  onClearCustomer={benefits.clearCustomer}
                  onRefresh={() => void benefits.load()}
                  onSearchChange={benefits.setSearch}
                  onSelectCustomer={(customer) => void benefits.selectCustomer(customer)}
                  results={benefits.results}
                  search={benefits.search}
                  selectedCustomer={benefits.selectedCustomer}
                />
              )}
              {activeTab === 'register' && (
                <RegisterPanel
                  amount={register.amount}
                  copy={copy}
                  isBusy={register.isBusy}
                  locale={locale}
                  onAmountChange={register.setAmount}
                  onSubmit={() => void register.submit()}
                  registerSession={register.registerSession}
                />
              )}
            </div>
          </section>
        </div>
      )}
    </div>
  );
}

function ToolTab({
  active,
  count,
  label,
  onClick,
  shortcut,
}: {
  active: boolean;
  count?: number;
  label: string;
  onClick: () => void;
  shortcut?: string;
}) {
  return (
    <button
      aria-pressed={active}
      className={active ? 'is-active' : ''}
      onClick={onClick}
      type="button"
    >
      {label}
      {Boolean(count) && <span>{count}</span>}
      {shortcut && <kbd>{shortcut}</kbd>}
    </button>
  );
}

function focusableElements(container: HTMLElement | null): HTMLElement[] {
  if (!container) return [];
  const selector = [
    'a[href]',
    'button:not([disabled])',
    'input:not([disabled])',
    'select:not([disabled])',
    'textarea:not([disabled])',
    '[tabindex]:not([tabindex="-1"])',
  ].join(',');
  return Array.from(container.querySelectorAll<HTMLElement>(selector)).filter(
    (element) => element.getClientRects().length > 0,
  );
}

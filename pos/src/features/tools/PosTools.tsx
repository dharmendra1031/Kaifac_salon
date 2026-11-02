import { useEffect, useRef, useState } from 'react';
import { posToolsTranslations } from '../../core/i18n';
import { usePosLocale } from '../../core/locale';
import type { PosSession, PosWorkspace } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';
import type { PosOpenRequest, PosToolTab } from '../../shared/types/posOperations';
import { BarcodePanel } from '../barcode/BarcodePanel';
import { useBarcode } from '../barcode/useBarcode';
import { CustomerBenefitsPanel } from '../customer-benefits/CustomerBenefitsPanel';
import { useCustomerBenefits } from '../customer-benefits/useCustomerBenefits';
import { HeldBillsPanel } from '../held-bills/HeldBillsPanel';
import { useHeldBills } from '../held-bills/useHeldBills';
import { RegisterPanel } from '../register/RegisterPanel';
import { useRegister } from '../register/useRegister';
import { EmployeeWorkReport } from '../reports/EmployeeWorkReport';
import { DayClosingReport } from '../reports/DayClosingReport';

export function PosTools({
  heldBills,
  openRequest,
  session,
}: {
  heldBills: ReturnType<typeof useHeldBills>;
  openRequest?: PosOpenRequest<PosToolTab> | null;
  session: PosSession;
}) {
  const { locale } = usePosLocale();
  const copy = posToolsTranslations[locale];
  const branchId = session.user.currentBranchId || session.user.defaultBranchId;
  const [isOpen, setIsOpen] = useState(false);
  // POS features depend on the effective modules of the current branch, not the user role alone.
  const [enabledModuleCodes, setEnabledModuleCodes] = useState<string[]>([]);
  const [businessDate, setBusinessDate] = useState<string | null>(null);
  const productsEnabled = enabledModuleCodes.includes('PRODUCTS');
  const benefitsEnabled = ['LOYALTY', 'MEMBERSHIP', 'PACKAGES'].some((code) =>
    enabledModuleCodes.includes(code),
  );
  const [activeTab, setActiveTab] = useState<PosToolTab>('held');
  const [reportTab, setReportTab] = useState<'employee' | 'dayClosing'>('employee');
  const canViewDayClosing = session.user.permissions.some((permission) =>
    ['reports.view', 'pos.day_closing_report'].includes(permission),
  );
  const overlayRef = useRef<HTMLDivElement>(null);
  const closeButtonRef = useRef<HTMLButtonElement>(null);
  const activeTabRef = useRef<PosToolTab>(activeTab);
  activeTabRef.current = activeTab;

  const barcode = useBarcode(session, branchId, locale, copy);
  const benefits = useCustomerBenefits({
    branchId,
    copy,
    enabled: benefitsEnabled && isOpen && activeTab === 'benefits',
    session,
  });
  const register = useRegister({
    active: isOpen && activeTab === 'register',
    branchId,
    session,
  });

  useEffect(() => {
    const controller = new AbortController();
    setEnabledModuleCodes([]); // Fail closed while switching/loading branch permissions.
    setBusinessDate(null);
    void apiRequest<PosWorkspace>(
      `/api/pos/workspace?branchId=${encodeURIComponent(branchId)}`,
      { signal: controller.signal },
      session.accessToken,
    )
      .then((workspace) => {
        if (!controller.signal.aborted) {
          setEnabledModuleCodes(workspace.enabledModuleCodes ?? []);
          setBusinessDate(workspace.branch.todayLocalDate);
        }
      })
      .catch(() => {
        if (!controller.signal.aborted) setEnabledModuleCodes([]);
      });
    return () => controller.abort();
  }, [branchId, session.accessToken]);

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
      document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const previousBodyOverflow = document.body.style.overflow;
    const focusFrame = window.requestAnimationFrame(() => {
      if (activeTabRef.current === 'barcode') barcode.focus();
      else if (activeTabRef.current === 'held' && heldBills.activeDraft.lines.length > 0)
        overlayRef.current?.querySelector<HTMLInputElement>('.hold-current-card input')?.focus();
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
      }, 0);
    };
  }, [isOpen]);

  function openTools(tab: PosToolTab) {
    if (tab === 'barcode' && !productsEnabled) return;
    if (tab === 'benefits' && !benefitsEnabled) return;
    setActiveTab(tab);
    setIsOpen(true);
    if (tab === 'held') void heldBills.refreshHeldBills(false);
    if (tab === 'barcode') barcode.focus();
  }

  const activeError =
    activeTab === 'held'
      ? heldBills.error
      : activeTab === 'barcode'
        ? barcode.error
        : activeTab === 'benefits'
          ? benefits.error
          : activeTab === 'register'
            ? register.error
            : null;
  const activeNotice =
    activeTab === 'held'
      ? heldBills.notice
      : activeTab === 'barcode'
        ? barcode.notice
        : activeTab === 'register'
          ? register.notice
          : null;

  return (
    <div className="pos-tools-shell">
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
          <section
            className={`pos-tools-workspace${activeTab === 'reports' ? ' pos-tools-workspace--reports' : ''}`}
          >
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
                onClick={() => {
                  setActiveTab('held');
                  void heldBills.refreshHeldBills(false);
                }}
                count={heldBills.heldBills.length}
              />
              {productsEnabled && (
                <ToolTab
                  active={activeTab === 'barcode'}
                  label={copy.barcode}
                  onClick={() => {
                    setActiveTab('barcode');
                    barcode.focus();
                  }}
                  shortcut={copy.shortcut}
                />
              )}
              {benefitsEnabled && (
                <ToolTab
                  active={activeTab === 'benefits'}
                  label={copy.benefits}
                  onClick={() => setActiveTab('benefits')}
                />
              )}
              <ToolTab
                active={activeTab === 'register'}
                label="Cash register"
                onClick={() => setActiveTab('register')}
              />
              <ToolTab
                active={activeTab === 'reports'}
                label="Reports"
                onClick={() => setActiveTab('reports')}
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
                  isLoading={heldBills.isLoading}
                  isSaving={heldBills.isSaving}
                  locale={locale}
                  onDelete={heldBills.deleteHeldBill}
                  invalidLegacyBills={heldBills.invalidLegacyBills}
                  onDiscardInvalidLegacy={heldBills.discardInvalidLegacyBill}
                  onResetActiveBranch={heldBills.resetActiveBranch}
                  canResetActiveBranch={heldBills.canResetActiveBranch}
                  onHold={async () => {
                    const held = await heldBills.holdCurrentBill();
                    if (held) setIsOpen(false);
                    return held;
                  }}
                  onHoldLabelChange={heldBills.setHoldLabel}
                  onRestore={async (bill) => {
                    const restored = await heldBills.restoreHeldBill(bill);
                    if (restored) setIsOpen(false);
                    return restored;
                  }}
                />
              )}
              {activeTab === 'barcode' && productsEnabled && (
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
              {activeTab === 'benefits' && benefitsEnabled && (
                <CustomerBenefitsPanel
                  benefits={benefits.benefits}
                  enabledModuleCodes={enabledModuleCodes}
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
                  canApproveVariance={register.canApproveVariance}
                  cashRegisterRequired={register.cashRegisterRequired}
                  copy={copy}
                  isBusy={register.isBusy}
                  locale={locale}
                  onAmountChange={register.setAmount}
                  onApproveVariance={register.approveVariance}
                  onSubmit={() => void register.submit()}
                  pendingVariances={register.pendingVariances}
                  registerSession={register.registerSession}
                />
              )}
              {activeTab === 'reports' && businessDate && (
                <>
                  {canViewDayClosing && (
                    <div className="pos-report-switch" role="group" aria-label="Report type">
                      <button
                        type="button"
                        aria-pressed={reportTab === 'employee'}
                        onClick={() => setReportTab('employee')}
                      >
                        Employee work
                      </button>
                      <button
                        type="button"
                        aria-pressed={reportTab === 'dayClosing'}
                        onClick={() => setReportTab('dayClosing')}
                      >
                        Day Closing Report
                      </button>
                    </div>
                  )}
                  {reportTab === 'dayClosing' && canViewDayClosing ? (
                    <DayClosingReport
                      branchId={branchId}
                      businessDate={businessDate}
                      session={session}
                    />
                  ) : (
                    <EmployeeWorkReport businessDate={businessDate} session={session} />
                  )}
                </>
              )}
              {activeTab === 'reports' && !businessDate && (
                <p role="status">Employee report is unavailable until this branch loads.</p>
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

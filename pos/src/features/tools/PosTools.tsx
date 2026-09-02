import {
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import { ApiError, apiRequest } from '../../core/apiClient';
import { posToolsTranslations } from '../../core/i18n';
import { usePosLocale, type PosLocale } from '../../core/locale';
import { OPEN_POS_TOOLS_EVENT } from '../../core/posEvents';
import type {
  PosCatalogItem,
  PosCustomerSummary,
  PosSaleDraft,
  PosSession,
} from '../../core/types';
import {
  POS_ADD_ITEM_EVENT,
  POS_DRAFT_CHANGED_EVENT,
  clearStoredPosDraft,
  readStoredPosDraft,
  writeStoredPosDraft,
} from '../sale/PosSaleProvider';
import { InvoiceManagement } from '../invoices/InvoiceManagement';
import {
  captureHeldSaleContext,
  queueHeldSaleContextRestore,
  type HeldSaleContext,
} from '../sale/PosFullStateBridge';

type PhaseFiveTab = 'held' | 'barcode' | 'benefits' | 'register';

type CashRegisterSession = {
  id: string;
  openedAtUtc: string;
  openingFloatAmount: number;
  status: string;
  expectedCashAmount: number | null;
  declaredCashAmount: number | null;
  varianceAmount: number | null;
  approvalStatus: string;
};

type HeldBill = {
  schemaVersion: number;
  id: string;
  branchId: number;
  label: string;
  createdAtUtc: string;
  draft: PosSaleDraft;
  context?: HeldSaleContext;
};

const HELD_BILL_SCHEMA_VERSION = 2;

type PosCustomerOption = Pick<PosCustomerSummary, 'id' | 'code' | 'fullName' | 'mobile'>;

type PosCustomerBenefits = {
  customer: PosCustomerOption;
  loyalty: {
    currentPoints: number;
    lastTransactionAtUtc: string | null;
  };
  memberships: Array<{
    id: string;
    membershipPlanId: string;
    code: string;
    nameEnglish: string;
    nameArabic: string;
    discountPercentageSnapshot: number;
    startDate: string;
    expiryDate: string;
    status: string;
  }>;
  packages: Array<{
    id: string;
    servicePackageId: string;
    code: string;
    nameEnglish: string;
    nameArabic: string;
    startDate: string;
    expiryDate: string;
    status: string;
    balances: Array<{
      serviceId: string;
      serviceNameEnglish: string;
      serviceNameArabic: string;
      allowedQuantitySnapshot: number;
      consumedQuantity: number;
      remainingQuantity: number;
    }>;
  }>;
};

type PhaseFiveCopy = (typeof posToolsTranslations)['en'];

const HELD_BILLS_STORAGE_PREFIX = 'SALON:pos:held-bills:';

export function PosTools({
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
  // POS tools ke saare labels ek central 3-language source se resolve hote hain.
  const copy: PhaseFiveCopy = posToolsTranslations[locale];
  const branchId = session.user.currentBranchId || session.user.defaultBranchId;
  const heldStorageKey = `${HELD_BILLS_STORAGE_PREFIX}${session.user.salonId}:${branchId}`;

  const [isOpen, setIsOpen] = useState(false);
  const [activeTab, setActiveTab] = useState<PhaseFiveTab>('held');
  const [activeDraft, setActiveDraft] = useState<PosSaleDraft | null>(
    () => readStoredPosDraft(branchId),
  );
  const [heldBills, setHeldBills] = useState<HeldBill[]>(
    () => readHeldBills(heldStorageKey, branchId),
  );
  const [holdLabel, setHoldLabel] = useState('');

  const [barcodeValue, setBarcodeValue] = useState('');
  const [barcodeMatches, setBarcodeMatches] = useState<PosCatalogItem[]>([]);
  const [isScanning, setIsScanning] = useState(false);
  const barcodeInputRef = useRef<HTMLInputElement>(null);

  const [customerSearch, setCustomerSearch] = useState('');
  const [customerResults, setCustomerResults] = useState<PosCustomerOption[]>([]);
  const [selectedCustomer, setSelectedCustomer] = useState<PosCustomerOption | null>(null);
  const [customerBenefits, setCustomerBenefits] = useState<PosCustomerBenefits | null>(null);
  const [isSearchingCustomers, setIsSearchingCustomers] = useState(false);
  const [isLoadingBenefits, setIsLoadingBenefits] = useState(false);
  const benefitsRequestSequence = useRef(0);
  const [registerSession, setRegisterSession] = useState<CashRegisterSession | null>(null);
  const [registerAmount, setRegisterAmount] = useState('');
  const [isRegisterBusy, setIsRegisterBusy] = useState(false);

  useEffect(() => () => {
    benefitsRequestSequence.current += 1;
  }, []);

  const [notice, setNotice] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const launcherRef = useRef<HTMLButtonElement>(null);
  const overlayRef = useRef<HTMLDivElement>(null);
  const closeButtonRef = useRef<HTMLButtonElement>(null);
  const activeTabRef = useRef<PhaseFiveTab>(activeTab);
  activeTabRef.current = activeTab;

  const activeHasData = Boolean(
    activeDraft?.lines.length ||
    activeDraft?.guestMobile.trim() ||
    activeDraft?.notes.trim() ||
    activeDraft?.discount.valueText.trim(),
  );

  useEffect(() => {
    benefitsRequestSequence.current += 1;
    setIsLoadingBenefits(false);
    setActiveDraft(readStoredPosDraft(branchId));
    setHeldBills(readHeldBills(heldStorageKey, branchId));
    setSelectedCustomer(null);
    setCustomerBenefits(null);
    setCustomerSearch('');
    setCustomerResults([]);
    setBarcodeValue('');
    setBarcodeMatches([]);
    setError(null);
    setNotice(null);
  }, [branchId, heldStorageKey]);

  useEffect(() => {
    const handleDraftChanged = (event: Event) => {
      const next = (event as CustomEvent<PosSaleDraft>).detail;
      if (next?.branchId === branchId) setActiveDraft(next);
    };
    window.addEventListener(POS_DRAFT_CHANGED_EVENT, handleDraftChanged);
    return () => window.removeEventListener(POS_DRAFT_CHANGED_EVENT, handleDraftChanged);
  }, [branchId]);

  useEffect(() => {
    const handleShortcut = (event: KeyboardEvent) => {
      if (!(event.ctrlKey || event.metaKey) || event.key.toLowerCase() !== 'b') return;
      event.preventDefault();
      setIsOpen(true);
      setActiveTab('barcode');
      window.setTimeout(() => barcodeInputRef.current?.focus(), 0);
    };
    window.addEventListener('keydown', handleShortcut);
    return () => window.removeEventListener('keydown', handleShortcut);
  }, []);

  useEffect(() => {
    const handleOpenTools = (event: Event) => {
      const requestedTab = (event as CustomEvent<PhaseFiveTab>).detail;
      const nextTab = requestedTab === 'barcode' || requestedTab === 'benefits' || requestedTab === 'register' ? requestedTab : 'held';
      setActiveTab(nextTab);
      setIsOpen(true);
      setError(null);
      setNotice(null);
      if (nextTab === 'barcode') window.setTimeout(() => barcodeInputRef.current?.focus(), 0);
    };
    window.addEventListener(OPEN_POS_TOOLS_EVENT, handleOpenTools);
    return () => window.removeEventListener(OPEN_POS_TOOLS_EVENT, handleOpenTools);
  }, []);

  useEffect(() => {
    if (!isOpen || activeTab !== 'register') return;
    let mounted = true;
    setIsRegisterBusy(true);
    apiRequest<CashRegisterSession | null>(
      `/api/pos/register/current?branchId=${encodeURIComponent(branchId)}`,
      {},
      session.accessToken,
    ).then((result) => {
      if (mounted) setRegisterSession(result);
    }).catch((caught: unknown) => {
      if (mounted) setError(errorMessage(caught, 'Unable to load cash register.'));
    }).finally(() => {
      if (mounted) setIsRegisterBusy(false);
    });
    return () => { mounted = false; };
  }, [activeTab, branchId, isOpen, session.accessToken]);

  async function submitRegister(): Promise<void> {
    const amount = Number(registerAmount);
    if (!Number.isFinite(amount) || amount < 0) {
      setError('Enter a valid non-negative cash amount.');
      return;
    }
    setIsRegisterBusy(true);
    setError(null);
    try {
      const path = registerSession ? '/api/pos/register/close' : '/api/pos/register/open';
      const body = registerSession
        ? { branchId, declaredCashAmount: amount }
        : { branchId, openingFloatAmount: amount };
      const result = await apiRequest<CashRegisterSession>(path, {
        method: 'POST',
        body: JSON.stringify(body),
      }, session.accessToken);
      setRegisterSession(result.status === 'OPEN' ? result : null);
      setRegisterAmount('');
      setNotice(result.status === 'OPEN'
        ? 'Cash register opened.'
        : result.approvalStatus === 'PENDING'
          ? `Register closed with variance ${result.varianceAmount ?? 0}; manager approval is required.`
          : 'Cash register closed and reconciled.');
    } catch (caught) {
      setError(errorMessage(caught, 'Unable to update cash register.'));
    } finally {
      setIsRegisterBusy(false);
    }
  }

  useEffect(() => {
    if (!isOpen) return;

    const previouslyFocused = document.activeElement instanceof HTMLElement
      ? document.activeElement
      : launcherRef.current;
    const previousBodyOverflow = document.body.style.overflow;
    const focusFrame = window.requestAnimationFrame(() => {
      if (activeTabRef.current === 'barcode') barcodeInputRef.current?.focus();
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
      if (event.shiftKey && (document.activeElement === first || !overlayRef.current?.contains(document.activeElement))) {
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

  useEffect(() => {
    const query = customerSearch.trim();
    if (activeTab !== 'benefits' || selectedCustomer || query.length < 2) {
      setCustomerResults([]);
      setIsSearchingCustomers(false);
      return;
    }

    const controller = new AbortController();
    const timer = window.setTimeout(() => {
      void searchCustomers(query, controller.signal);
    }, 300);

    return () => {
      window.clearTimeout(timer);
      controller.abort();
    };
  }, [activeTab, branchId, customerSearch, selectedCustomer, session.accessToken]);

  function openTools(tab: PhaseFiveTab) {
    setActiveTab(tab);
    setIsOpen(true);
    setError(null);
    setNotice(null);
    if (tab === 'barcode') {
      window.setTimeout(() => barcodeInputRef.current?.focus(), 0);
    }
  }

  function saveHeldBills(next: HeldBill[]): boolean {
    try {
      window.localStorage.setItem(heldStorageKey, JSON.stringify(next));
      setHeldBills(next);
      return true;
    } catch {
      setError(copy.holdStorageFailed);
      return false;
    }
  }

  function holdCurrentBill() {
    const draft = readStoredPosDraft(branchId) ?? activeDraft;
    if (!draft || draft.lines.length === 0) {
      setError(copy.noActiveBill);
      return;
    }
    if (heldBills.length >= 25) {
      setError(copy.holdLimit);
      return;
    }

    const nextBill: HeldBill = {
      schemaVersion: HELD_BILL_SCHEMA_VERSION,
      id: createKey('held'),
      branchId,
      label: holdLabel.trim() || draft.guestName.trim() || `${copy.currentBill} ${heldBills.length + 1}`,
      createdAtUtc: new Date().toISOString(),
      draft,
      context: captureHeldSaleContext(branchId),
    };
    if (!saveHeldBills([nextBill, ...heldBills])) return;

    clearStoredPosDraft(branchId);
    setNotice(copy.heldSuccess);
    window.location.reload();
  }

  function restoreHeldBill(bill: HeldBill) {
    if (activeHasData && !window.confirm(copy.replaceBill)) return;
    if (bill.context && !queueHeldSaleContextRestore(session, bill.id, bill.context)) {
      setError(copy.holdStorageFailed);
      return;
    }
    const next = heldBills.filter((item) => item.id !== bill.id);
    if (!saveHeldBills(next)) return;
    writeStoredPosDraft(bill.draft);
    window.location.reload();
  }

  function deleteHeldBill(bill: HeldBill) {
    if (!window.confirm(copy.deleteBill)) return;
    saveHeldBills(heldBills.filter((item) => item.id !== bill.id));
  }

  async function submitBarcode() {
    const query = barcodeValue.trim();
    if (!query) return;

    setIsScanning(true);
    setError(null);
    setNotice(null);
    setBarcodeMatches([]);

    try {
      const result = await apiRequest<PosCatalogItem[]>(
        `/api/pos/catalog?branchId=${encodeURIComponent(branchId)}&search=${encodeURIComponent(query)}&limit=20`,
        {},
        session.accessToken,
      );
      const exactCode = result.filter((item) =>
        item.code.localeCompare(query, undefined, { sensitivity: 'accent' }) === 0);
      const matches = exactCode.length > 0 ? exactCode : result;

      if (matches.length === 1) {
        addCatalogItem(matches[0]);
      } else if (matches.length > 1) {
        setBarcodeMatches(matches);
        setNotice(copy.multipleMatches);
      } else {
        setError(copy.noBarcodeMatch);
      }
    } catch (caught: unknown) {
      setError(errorMessage(caught, copy.scanFailed));
    } finally {
      setIsScanning(false);
    }
  }

  function addCatalogItem(item: PosCatalogItem) {
    if (item.type === 'PRODUCT' && item.trackStock && item.availableQuantity <= 0) {
      setError(copy.outOfStock);
      return;
    }
    window.dispatchEvent(new CustomEvent<PosCatalogItem>(POS_ADD_ITEM_EVENT, {
      detail: item,
    }));
    setBarcodeValue('');
    setBarcodeMatches([]);
    setError(null);
    setNotice(`${localName(item, locale)} · ${copy.addedToCart}`);
    window.setTimeout(() => barcodeInputRef.current?.focus(), 0);
  }

  async function searchCustomers(query: string, signal: AbortSignal) {
    setIsSearchingCustomers(true);
    setError(null);
    try {
      const result = await apiRequest<PosCustomerOption[]>(
        `/api/pos/customers?branchId=${encodeURIComponent(branchId)}&search=${encodeURIComponent(query)}&limit=10`,
        { signal },
        session.accessToken,
      );
      if (!signal.aborted) setCustomerResults(result);
    } catch (caught: unknown) {
      if (!signal.aborted) {
        setCustomerResults([]);
        setError(errorMessage(caught, copy.benefitsLoadFailed));
      }
    } finally {
      if (!signal.aborted) setIsSearchingCustomers(false);
    }
  }

  async function selectBenefitCustomer(customer: PosCustomerOption) {
    setSelectedCustomer(customer);
    setCustomerSearch('');
    setCustomerResults([]);
    await loadBenefits(customer);
  }

  async function loadBenefits(customer = selectedCustomer) {
    if (!customer) return;
    const requestId = ++benefitsRequestSequence.current;
    setIsLoadingBenefits(true);
    setError(null);
    setNotice(null);
    try {
      const result = await apiRequest<PosCustomerBenefits>(
        `/api/pos/customer-benefits?branchId=${encodeURIComponent(branchId)}&customerId=${encodeURIComponent(customer.id)}`,
        {},
        session.accessToken,
      );
      if (benefitsRequestSequence.current !== requestId) return;
      setCustomerBenefits(result);
    } catch (caught: unknown) {
      if (benefitsRequestSequence.current === requestId) {
        setCustomerBenefits(null);
        setError(errorMessage(caught, copy.benefitsLoadFailed));
      }
    } finally {
      if (benefitsRequestSequence.current === requestId) setIsLoadingBenefits(false);
    }
  }

  function clearBenefitCustomer() {
    benefitsRequestSequence.current += 1;
    setIsLoadingBenefits(false);
    setSelectedCustomer(null);
    setCustomerBenefits(null);
    setCustomerSearch('');
    setCustomerResults([]);
    setError(null);
    setNotice(null);
  }

  const membershipItems = useMemo(
    () => customerBenefits?.memberships ?? [],
    [customerBenefits],
  );
  const packageItems = useMemo(
    () => customerBenefits?.packages ?? [],
    [customerBenefits],
  );
  const toolsLauncherLabel = heldBills.length > 0
    ? `${copy.tools}. ${heldBills.length} ${copy.heldBills}.`
    : copy.tools;

  return (
    <div className="phase-five-shell">
      <InvoiceManagement
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onSwitchBranch={onSwitchBranch}
      />
      <button
        aria-controls="pos-tools-dialog"
        aria-expanded={isOpen}
        aria-haspopup="dialog"
        aria-label={toolsLauncherLabel}
        className="phase-five-launcher"
        onClick={() => openTools('held')}
        ref={launcherRef}
        style={{ justifyContent: 'center' }}
        title={toolsLauncherLabel}
        type="button"
      >
        <svg aria-hidden="true" focusable="false" viewBox="0 0 24 24" width="20" height="20">
          <path d="M4 7h9M17 7h3M4 17h3M11 17h9M13 4v6M7 14v6" fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="1.8" />
          <circle cx="15" cy="7" r="2" fill="none" stroke="currentColor" strokeWidth="1.8" />
          <circle cx="9" cy="17" r="2" fill="none" stroke="currentColor" strokeWidth="1.8" />
        </svg>
        {copy.tools}
        {heldBills.length > 0 && (
          <span
            aria-hidden="true"
            style={{ insetInlineEnd: '-5px', position: 'absolute', top: '-5px' }}
          >
            {heldBills.length}
          </span>
        )}
      </button>

      {isOpen && (
        <div
          aria-label={copy.tools}
          aria-modal="true"
          className="phase-five-overlay"
          id="pos-tools-dialog"
          onMouseDown={(event) => {
            if (event.target === event.currentTarget) setIsOpen(false);
          }}
          ref={overlayRef}
          role="dialog"
          tabIndex={-1}
        >
          <section className="phase-five-workspace">
            <header className="phase-five-header">
              <div>
                <small>{session.user.branches.find((branch) => branch.branchId === branchId)?.name}</small>
                <h2>{copy.tools}</h2>
              </div>
              <button
                aria-label={copy.close}
                className="button-secondary"
                onClick={() => setIsOpen(false)}
                ref={closeButtonRef}
                type="button"
              >
                {copy.close}
              </button>
            </header>

            <nav className="phase-five-tabs" aria-label={copy.tools}>
              <button
                aria-pressed={activeTab === 'held'}
                className={activeTab === 'held' ? 'is-active' : ''}
                onClick={() => setActiveTab('held')}
                type="button"
              >
                {copy.heldBills}
                {heldBills.length > 0 && <span>{heldBills.length}</span>}
              </button>
              <button
                aria-pressed={activeTab === 'barcode'}
                className={activeTab === 'barcode' ? 'is-active' : ''}
                onClick={() => {
                  setActiveTab('barcode');
                  window.setTimeout(() => barcodeInputRef.current?.focus(), 0);
                }}
                type="button"
              >
                {copy.barcode}
                <kbd>{copy.shortcut}</kbd>
              </button>
              <button
                aria-pressed={activeTab === 'benefits'}
                className={activeTab === 'benefits' ? 'is-active' : ''}
                onClick={() => setActiveTab('benefits')}
                type="button"
              >
                {copy.benefits}
              </button>
              <button
                aria-pressed={activeTab === 'register'}
                className={activeTab === 'register' ? 'is-active' : ''}
                onClick={() => setActiveTab('register')}
                type="button"
              >
                Cash register
              </button>
            </nav>

            {error && <div className="global-alert" role="alert">{error}</div>}
            {notice && <div className="phase-five-notice" role="status">{notice}</div>}

            <div className="phase-five-content">
              {activeTab === 'register' && (
                <section className="phase-five-panel">
                  <div className="phase-five-section-heading">
                    <div>
                      <h3>{registerSession ? 'Open cash register' : 'Start cash register'}</h3>
                      <small>
                        {registerSession
                          ? `Opened ${formatDateTime(registerSession.openedAtUtc, locale)} · Float ${registerSession.openingFloatAmount}`
                          : 'One open register is allowed per cashier and branch.'}
                      </small>
                    </div>
                  </div>
                  <form
                    className="barcode-form"
                    onSubmit={(event) => { event.preventDefault(); void submitRegister(); }}
                  >
                    <label>
                      <span>{registerSession ? 'Declared cash at close' : 'Opening float'}</span>
                      <input
                        inputMode="decimal"
                        min="0"
                        onChange={(event) => setRegisterAmount(event.target.value)}
                        step="0.001"
                        type="number"
                        value={registerAmount}
                      />
                    </label>
                    <button className="button-primary" disabled={isRegisterBusy || !registerAmount} type="submit">
                      {isRegisterBusy ? copy.loading : registerSession ? 'Close register' : 'Open register'}
                    </button>
                  </form>
                  {registerSession && (
                    <small className="phase-five-help">
                      Expected cash = opening float + cash received − cash change − cash refunds.
                      Any variance must be approved by a manager.
                    </small>
                  )}
                </section>
              )}

              {activeTab === 'held' && (
                <section className="phase-five-panel held-bills-panel">
                  <div className="phase-five-section-heading">
                    <div>
                      <h3>{copy.currentBill}</h3>
                      <small>
                        {activeDraft?.lines.length ?? 0} {copy.items}
                        {activeDraft?.guestName ? ` · ${activeDraft.guestName}` : ''}
                      </small>
                    </div>
                  </div>

                  <div className="hold-current-card">
                    <label>
                      <span>{copy.holdName}</span>
                      <input
                        onChange={(event) => setHoldLabel(event.target.value)}
                        placeholder={copy.holdNamePlaceholder}
                        value={holdLabel}
                      />
                    </label>
                    <button
                      className="button-primary"
                      disabled={!activeDraft?.lines.length}
                      onClick={holdCurrentBill}
                      type="button"
                    >
                      {copy.holdBill}
                    </button>
                  </div>

                  <small className="phase-five-help">{copy.restoreNote}</small>

                  <div className="held-bill-list">
                    {heldBills.length === 0 ? (
                      <div className="empty-state">
                        <strong>{copy.noHeldBills}</strong>
                      </div>
                    ) : heldBills.map((bill) => (
                      <article className="held-bill-card" key={bill.id}>
                        <div>
                          <strong>{bill.label}</strong>
                          <small>
                            {bill.draft.lines.length} {copy.items}
                            {bill.draft.guestMobile ? ` · ${bill.draft.guestMobile}` : ''}
                          </small>
                          <small>{formatDateTime(bill.createdAtUtc, locale)}</small>
                        </div>
                        <div>
                          <button className="button-primary" onClick={() => restoreHeldBill(bill)} type="button">
                            {copy.restore}
                          </button>
                          <button className="button-secondary" onClick={() => deleteHeldBill(bill)} type="button">
                            {copy.delete}
                          </button>
                        </div>
                      </article>
                    ))}
                  </div>
                </section>
              )}

              {activeTab === 'barcode' && (
                <section className="phase-five-panel barcode-panel">
                  <div className="phase-five-section-heading">
                    <div>
                      <h3>{copy.scanTitle}</h3>
                      <small>{copy.scanHint}</small>
                    </div>
                  </div>

                  <form
                    className="barcode-form"
                    onSubmit={(event) => {
                      event.preventDefault();
                      void submitBarcode();
                    }}
                  >
                    <input
                      autoComplete="off"
                      inputMode="numeric"
                      onChange={(event) => setBarcodeValue(event.target.value)}
                      placeholder={copy.scanPlaceholder}
                      ref={barcodeInputRef}
                      value={barcodeValue}
                    />
                    <button className="button-primary" disabled={isScanning || !barcodeValue.trim()} type="submit">
                      {isScanning ? copy.scanning : copy.scan}
                    </button>
                  </form>

                  {barcodeMatches.length > 0 && (
                    <div className="barcode-match-list">
                      {barcodeMatches.map((item) => {
                        const unavailable = item.type === 'PRODUCT' &&
                          item.trackStock &&
                          item.availableQuantity <= 0;
                        return (
                          <article key={`${item.type}-${item.id}`}>
                            <div>
                              <strong>{localName(item, locale)}</strong>
                              <small>{item.code} · {item.type}</small>
                            </div>
                            <button
                              className="button-primary"
                              disabled={unavailable}
                              onClick={() => addCatalogItem(item)}
                              type="button"
                            >
                              {unavailable ? copy.outOfStock : copy.scan}
                            </button>
                          </article>
                        );
                      })}
                    </div>
                  )}
                </section>
              )}

              {activeTab === 'benefits' && (
                <section className="phase-five-panel benefits-panel">
                  {!selectedCustomer ? (
                    <div className="benefit-customer-search">
                      <label>
                        <span>{copy.customerSearch}</span>
                        <input
                          onChange={(event) => setCustomerSearch(event.target.value)}
                          placeholder={copy.customerSearchPlaceholder}
                          value={customerSearch}
                        />
                        {customerSearch.trim().length < 2 && <small>{copy.searchHint}</small>}
                        {isSearchingCustomers && <small>{copy.loading}</small>}
                      </label>

                      {customerSearch.trim().length >= 2 &&
                        !isSearchingCustomers &&
                        customerResults.length === 0 && (
                          <small>{copy.noCustomers}</small>
                        )}

                      {customerResults.length > 0 && (
                        <div className="benefit-customer-results">
                          {customerResults.map((customer) => (
                            <button
                              key={customer.id}
                              onClick={() => void selectBenefitCustomer(customer)}
                              type="button"
                            >
                              <strong>{customer.fullName}</strong>
                              <small>{customer.code} · {customer.mobile}</small>
                            </button>
                          ))}
                        </div>
                      )}
                    </div>
                  ) : (
                    <>
                      <div className="selected-benefit-customer">
                        <div>
                          <small>{copy.customer}</small>
                          <strong>{selectedCustomer.fullName}</strong>
                          <span>{selectedCustomer.code} · {selectedCustomer.mobile}</span>
                        </div>
                        <div>
                          <button
                            className="button-secondary"
                            disabled={isLoadingBenefits}
                            onClick={() => void loadBenefits()}
                            type="button"
                          >
                            {copy.refresh}
                          </button>
                          <button className="button-secondary" onClick={clearBenefitCustomer} type="button">
                            {copy.clearCustomer}
                          </button>
                        </div>
                      </div>

                      {isLoadingBenefits ? (
                        <div className="empty-state"><strong>{copy.loading}</strong></div>
                      ) : customerBenefits && (
                        <div className="benefit-groups">
                          <section className="loyalty-card">
                            <small>{copy.loyaltyPoints}</small>
                            <strong>{customerBenefits.loyalty.currentPoints.toLocaleString(numberLocale(locale))}</strong>
                            <span>
                              {copy.lastActivity}: {customerBenefits.loyalty.lastTransactionAtUtc
                                ? formatDateTime(customerBenefits.loyalty.lastTransactionAtUtc, locale)
                                : '—'}
                            </span>
                          </section>

                          <section className="benefit-group">
                            <div className="phase-five-section-heading">
                              <h3>{copy.memberships}</h3>
                              <small>{membershipItems.length}</small>
                            </div>
                            {membershipItems.length === 0 ? (
                              <div className="empty-state"><strong>{copy.noMemberships}</strong></div>
                            ) : membershipItems.map((membership) => (
                              <article className="membership-card" key={membership.id}>
                                <div>
                                  <strong>{localizedSnapshotName(membership.nameEnglish, membership.nameArabic, locale)}</strong>
                                  <small>{membership.code}</small>
                                </div>
                                <span className={`benefit-status status-${membership.status.toLowerCase()}`}>
                                  {statusLabel(membership.status, copy)}
                                </span>
                                <small>
                                  {membership.discountPercentageSnapshot}% {copy.discount}
                                  {' · '}
                                  {copy.valid}: {membership.startDate} – {membership.expiryDate}
                                </small>
                              </article>
                            ))}
                          </section>

                          <section className="benefit-group">
                            <div className="phase-five-section-heading">
                              <h3>{copy.packages}</h3>
                              <small>{packageItems.length}</small>
                            </div>
                            {packageItems.length === 0 ? (
                              <div className="empty-state"><strong>{copy.noPackages}</strong></div>
                            ) : packageItems.map((item) => (
                              <article className="package-card" key={item.id}>
                                <header>
                                  <div>
                                    <strong>{localizedSnapshotName(item.nameEnglish, item.nameArabic, locale)}</strong>
                                    <small>{item.code} · {item.startDate} – {item.expiryDate}</small>
                                  </div>
                                  <span className={`benefit-status status-${item.status.toLowerCase()}`}>
                                    {statusLabel(item.status, copy)}
                                  </span>
                                </header>
                                <div className="package-balance-list">
                                  {item.balances.map((balance) => (
                                    <div key={balance.serviceId}>
                                      <span>{localizedSnapshotName(balance.serviceNameEnglish, balance.serviceNameArabic, locale)}</span>
                                      <strong>{balance.remainingQuantity} {copy.remaining}</strong>
                                      <small>{balance.consumedQuantity} {copy.used} / {balance.allowedQuantitySnapshot}</small>
                                    </div>
                                  ))}
                                </div>
                              </article>
                            ))}
                          </section>
                        </div>
                      )}
                    </>
                  )}
                </section>
              )}
            </div>
          </section>
        </div>
      )}
    </div>
  );
}

function readHeldBills(storageKey: string, branchId: number): HeldBill[] {
  try {
    const raw = window.localStorage.getItem(storageKey);
    if (!raw) return [];
    const value = JSON.parse(raw) as unknown;
    if (!Array.isArray(value)) return [];

    return value.flatMap((candidate) => {
      if (!candidate || typeof candidate !== 'object') return [];
      const bill = candidate as Partial<HeldBill>;
      if (
        typeof bill.id !== 'string' ||
        bill.branchId !== branchId ||
        typeof bill.label !== 'string' ||
        typeof bill.createdAtUtc !== 'string' ||
        !bill.draft ||
        bill.draft.branchId !== branchId ||
        !Array.isArray(bill.draft.lines)
      ) {
        return [];
      }
      return [{
        ...bill,
        schemaVersion: typeof bill.schemaVersion === 'number' ? bill.schemaVersion : 1,
        context: isHeldSaleContext(bill.context) ? bill.context : undefined,
      } as HeldBill];
    }).slice(0, 25);
  } catch {
    return [];
  }
}

function localName(item: PosCatalogItem, locale: PosLocale): string {
  return localizedSnapshotName(item.nameEnglish, item.nameArabic, locale);
}

function localizedSnapshotName(nameEnglish: string, nameArabic: string, locale: PosLocale): string {
  // Backend snapshot me abhi English/Arabic names hain; Hindi UI me English fallback blank text se safer hai.
  if (locale === 'ar' && nameArabic.trim()) return nameArabic;
  return nameEnglish;
}

function statusLabel(status: string, copy: PhaseFiveCopy): string {
  switch (status.toUpperCase()) {
    case 'ACTIVE': return copy.active;
    case 'PENDING': return copy.pending;
    case 'EXPIRED': return copy.expired;
    case 'CANCELLED': return copy.cancelled;
    case 'CONSUMED': return copy.consumed;
    default: return status.replaceAll('_', ' ');
  }
}

function numberLocale(locale: PosLocale): string {
  if (locale === 'ar') return 'ar';
  if (locale === 'hi') return 'hi-IN';
  return 'en-GB';
}

function formatDateTime(value: string, locale: PosLocale): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return new Intl.DateTimeFormat(numberLocale(locale), {
    dateStyle: 'medium',
    timeStyle: 'short',
  }).format(date);
}

function createKey(prefix: string): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return `${prefix}-${crypto.randomUUID()}`;
  }
  return `${prefix}-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

function errorMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiError) {
    const fieldMessage = Object.values(error.fieldErrors).flat()[0];
    return fieldMessage ?? error.message;
  }
  return error instanceof Error ? error.message : fallback;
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
  return Array.from(container.querySelectorAll<HTMLElement>(selector))
    .filter((element) => element.getClientRects().length > 0);
}

function isHeldSaleContext(value: unknown): value is HeldSaleContext {
  if (!value || typeof value !== 'object') return false;
  const context = value as Partial<HeldSaleContext>;
  return typeof context.customerCode === 'string'
    && typeof context.customerName === 'string'
    && typeof context.appointmentId === 'string'
    && Array.isArray(context.lines)
    && Array.isArray(context.payments);
}

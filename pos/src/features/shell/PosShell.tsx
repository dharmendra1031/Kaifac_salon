import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react';
import { ApiError, apiRequest } from '../../core/apiClient';
import { usePosLocale } from '../../core/locale';
import type {
  PosCatalogItem,
  PosInvoice,
  PosItemType,
  PosPaymentMethod,
  PosSaleQuote,
  PosSaleRequest,
  PosSession,
  PosWorkspace as PosWorkspaceResult,
} from '../../core/types';
import { PosSaleProvider, usePosSale } from '../sale/PosSaleProvider';

type RoleTranslationKey =
  | 'ownerRole'
  | 'adminRole'
  | 'branchManagerRole'
  | 'receptionistRole'
  | 'employeeRole';

type CatalogTranslationKey = 'service' | 'product' | 'membership' | 'package';

export function PosShell({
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
  return (
    <PosSaleProvider branchId={session.user.currentBranchId || session.user.defaultBranchId}>
      <PosWorkspace
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onSwitchBranch={onSwitchBranch}
      />
    </PosSaleProvider>
  );
}

function PosWorkspace({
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
  const { locale, t } = usePosLocale();
  const searchInputRef = useRef<HTMLInputElement>(null);
  const {
    draft,
    addItem,
    changeQuantity,
    removeItem,
    setGuestName,
    setGuestMobile,
    setNotes,
    setDiscount,
    reset,
  } = usePosSale();

  const [workspace, setWorkspace] = useState<PosWorkspaceResult | null>(null);
  const [catalog, setCatalog] = useState<PosCatalogItem[]>([]);
  const [search, setSearch] = useState('');
  const [typeFilter, setTypeFilter] = useState<'ALL' | PosItemType>('ALL');
  const [quote, setQuote] = useState<PosSaleQuote | null>(null);
  const [selectedPaymentMethodId, setSelectedPaymentMethodId] = useState('');
  const [cashTendered, setCashTendered] = useState('');
  const [externalReference, setExternalReference] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [isQuoting, setIsQuoting] = useState(false);
  const [isCompleting, setIsCompleting] = useState(false);
  const [isSwitchingBranch, setIsSwitchingBranch] = useState(false);
  const [validationAttempted, setValidationAttempted] = useState(false);
  const [isPaymentReviewOpen, setIsPaymentReviewOpen] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [completedInvoice, setCompletedInvoice] = useState<PosInvoice | null>(null);

  const hasDraftData = Boolean(
    draft.lines.length ||
    draft.guestName.trim() ||
    draft.guestMobile.trim() ||
    draft.notes.trim() ||
    draft.discount.valueText.trim() ||
    draft.discount.reason.trim(),
  );

  const hasDiscountValue = draft.discount.valueText.trim().length > 0;
  const guestNameMissing = validationAttempted && !draft.guestName.trim();
  const discountReasonMissing = validationAttempted &&
    hasDiscountValue &&
    !draft.discount.reason.trim();

  async function handleBranchChange(branchId: string) {
    if (!branchId || branchId === session.user.currentBranchId || isSwitchingBranch) return;
    if (hasDraftData && !window.confirm(t('switchBranchDraftConfirm'))) return;

    setIsSwitchingBranch(true);
    setError(null);
    try {
      await onSwitchBranch(branchId);
    } catch (requestError) {
      setError(requestError instanceof Error ? requestError.message : t('switchBranchFailed'));
    } finally {
      setIsSwitchingBranch(false);
    }
  }

  const roleLabel = session.user.roles
    .map((role) => localizeRole(role, t))
    .join(' · ') || localizeRole(session.user.userType, t);

  const filteredCatalog = useMemo(() => {
    const normalizedSearch = search.trim().toLocaleLowerCase(locale);
    return catalog.filter((item) => {
      if (typeFilter !== 'ALL' && item.type !== typeFilter) return false;
      if (!normalizedSearch) return true;
      return [item.code, item.nameEnglish, item.nameArabic]
        .some((value) => value.toLocaleLowerCase(locale).includes(normalizedSearch));
    });
  }, [catalog, locale, search, typeFilter]);

  const selectedPaymentMethod = workspace?.paymentMethods.find(
    (method) => method.salonPaymentMethodId === selectedPaymentMethodId,
  ) ?? null;

  useEffect(() => {
    const controller = new AbortController();
    void loadWorkspace(controller.signal);
    return () => controller.abort();
  }, [draft.branchId, session.accessToken]);

  useEffect(() => {
    setQuote(null);
    setCompletedInvoice(null);
    setIsPaymentReviewOpen(false);
  }, [draft]);

  useEffect(() => {
    setIsPaymentReviewOpen(false);
  }, [selectedPaymentMethodId, cashTendered, externalReference]);

  useEffect(() => {
    function focusCatalogSearch(event: KeyboardEvent) {
      const target = event.target as HTMLElement | null;
      const isTyping = target?.tagName === 'INPUT' ||
        target?.tagName === 'TEXTAREA' ||
        target?.tagName === 'SELECT' ||
        target?.isContentEditable;

      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 'k') {
        event.preventDefault();
        searchInputRef.current?.focus();
        return;
      }

      if (!isTyping && event.key === '/') {
        event.preventDefault();
        searchInputRef.current?.focus();
      }
    }

    window.addEventListener('keydown', focusCatalogSearch);
    return () => window.removeEventListener('keydown', focusCatalogSearch);
  }, []);

  async function loadWorkspace(signal?: AbortSignal) {
    setIsLoading(true);
    setError(null);
    try {
      const branchId = encodeURIComponent(draft.branchId);
      const [workspaceResult, catalogResult] = await Promise.all([
        apiRequest<PosWorkspaceResult>(
          `/api/pos/workspace?branchId=${branchId}`,
          { signal },
          session.accessToken,
        ),
        apiRequest<PosCatalogItem[]>(
          `/api/pos/catalog?branchId=${branchId}&limit=200`,
          { signal },
          session.accessToken,
        ),
      ]);

      setWorkspace(workspaceResult);
      setCatalog(catalogResult);
      setSelectedPaymentMethodId((current) =>
        workspaceResult.paymentMethods.some(
          (method) => method.salonPaymentMethodId === current,
        )
          ? current
          : workspaceResult.paymentMethods[0]?.salonPaymentMethodId ?? '',
      );
    } catch (caught: unknown) {
      if (signal?.aborted) return;
      setWorkspace(null);
      setCatalog([]);
      setError(errorMessage(caught, t('catalogLoadFailed')));
    } finally {
      if (!signal?.aborted) setIsLoading(false);
    }
  }

  function buildSaleRequest(): PosSaleRequest {
    const discountValue = Number(draft.discount.valueText);
    const hasDiscount = hasDiscountValue &&
      Number.isFinite(discountValue) &&
      discountValue > 0;

    return {
      branchId: draft.branchId,
      customerId: null,
      guestName: draft.guestName.trim() || null,
      guestMobile: draft.guestMobile.trim() || null,
      appointmentId: null,
      localBusinessDate: workspace?.branch.todayLocalDate ?? null,
      notes: draft.notes.trim() || null,
      lines: draft.lines.map((line) => ({
        type: line.type,
        itemId: line.id,
        quantity: line.quantity,
        chargedUnitPrice: null,
        priceOverrideReason: null,
        notes: null,
        employees: [],
      })),
      discounts: hasDiscount
        ? [{
            lineIndex: null,
            calculationMethod: draft.discount.calculationMethod,
            value: discountValue,
            reason: draft.discount.reason.trim(),
          }]
        : [],
    };
  }

  async function calculateQuote() {
    setValidationAttempted(true);
    if (
      !workspace ||
      draft.lines.length === 0 ||
      !draft.guestName.trim() ||
      (hasDiscountValue && !draft.discount.reason.trim())
    ) {
      return;
    }

    setIsQuoting(true);
    setError(null);
    try {
      const result = await apiRequest<PosSaleQuote>(
        '/api/pos/quote',
        {
          method: 'POST',
          body: JSON.stringify({ sale: buildSaleRequest() }),
        },
        session.accessToken,
      );
      setQuote(result);
      if (selectedPaymentMethod?.isCash) {
        setCashTendered(String(result.totals.grandTotalAmount));
      }
    } catch (caught: unknown) {
      setQuote(null);
      setError(errorMessage(caught, t('quoteFailed')));
    } finally {
      setIsQuoting(false);
    }
  }

  async function completeSale() {
    if (!workspace || !quote || !workspace.branch.canCreateSale) return;

    const total = quote.totals.grandTotalAmount;
    const payments = total === 0
      ? []
      : selectedPaymentMethod
        ? [{
            salonPaymentMethodId: selectedPaymentMethod.salonPaymentMethodId,
            amount: total,
            cashTenderedAmount: selectedPaymentMethod.isCash ? Number(cashTendered) : null,
            externalReference: selectedPaymentMethod.isCash
              ? null
              : externalReference.trim() || null,
            maskedDisplayData: null,
          }]
        : [];

    setIsCompleting(true);
    setError(null);
    try {
      const result = await apiRequest<PosInvoice>(
        '/api/pos/sales',
        {
          method: 'POST',
          body: JSON.stringify({
            sale: buildSaleRequest(),
            payments,
            idempotencyKey: createIdempotencyKey(),
          }),
        },
        session.accessToken,
      );
      setCompletedInvoice(result);
      setIsPaymentReviewOpen(false);
    } catch (caught: unknown) {
      setError(errorMessage(caught, t('saleFailed')));
    } finally {
      setIsCompleting(false);
    }
  }

  function handleReset() {
    if (!hasDraftData || window.confirm(t('clearDraftConfirm'))) {
      resetSale();
    }
  }

  function resetSale() {
    reset();
    setQuote(null);
    setCompletedInvoice(null);
    setCashTendered('');
    setExternalReference('');
    setValidationAttempted(false);
    setIsPaymentReviewOpen(false);
    setError(null);
    setSearch('');
    setTypeFilter('ALL');
  }

  function handleLogout() {
    if (hasDraftData && !window.confirm(t('logoutDraftConfirm'))) return;
    onLogout();
  }

  function changeLineQuantity(item: PosCatalogItem, next: number) {
    if (!Number.isFinite(next)) return;
    if (next <= 0) {
      removeItem(item.id);
      return;
    }
    changeQuantity(item.id, next);
  }

  function selectPaymentMethod(method: PosPaymentMethod) {
    setSelectedPaymentMethodId(method.salonPaymentMethodId);
    setExternalReference('');
    if (quote && method.isCash) {
      setCashTendered(String(quote.totals.grandTotalAmount));
    } else {
      setCashTendered('');
    }
  }

  const currency = quote?.totals.currencyCode ?? workspace?.branch.currencyCode ?? '';
  const digits = quote?.totals.currencyDecimalDigits ?? workspace?.branch.currencyDecimalDigits ?? 2;
  const itemCountLabel = locale === 'ar' ? 'عنصر' : 'items';
  const cashTenderedValue = Number(cashTendered);
  const cashTenderedIsValid = Number.isFinite(cashTenderedValue);
  const cashShortfall = quote && selectedPaymentMethod?.isCash && cashTenderedIsValid
    ? Math.max(quote.totals.grandTotalAmount - cashTenderedValue, 0)
    : 0;
  const cashChange = quote && selectedPaymentMethod?.isCash && cashTenderedIsValid
    ? Math.max(cashTenderedValue - quote.totals.grandTotalAmount, 0)
    : 0;
  const paymentReferenceMissing = validationAttempted &&
    Boolean(quote && selectedPaymentMethod && !selectedPaymentMethod.isCash) &&
    !externalReference.trim();
  const cashPaymentInvalid = validationAttempted &&
    Boolean(quote && selectedPaymentMethod?.isCash) &&
    (!cashTenderedIsValid || cashShortfall > 0);

  const canRequestQuote = Boolean(
    workspace?.branch.canCreateSale &&
    draft.lines.length > 0,
  );

  const canComplete = Boolean(
    quote &&
    workspace?.branch.canCreateSale &&
    (quote.totals.grandTotalAmount === 0 || (
      selectedPaymentMethod &&
      (selectedPaymentMethod.isCash
        ? cashTenderedIsValid && cashTenderedValue >= quote.totals.grandTotalAmount
        : externalReference.trim().length > 0)
    )),
  );

  const canRequestPaymentReview = Boolean(
    quote &&
    workspace?.branch.canCreateSale &&
    (quote.totals.grandTotalAmount === 0 || selectedPaymentMethod),
  );

  function requestPaymentReview() {
    setValidationAttempted(true);
    if (!canComplete) return;
    setIsPaymentReviewOpen(true);
  }

  return (
    <div className="pos-app">
      <header className="pos-header">
        <div>
          <h1>{t('newSale')}</h1>
          <span>{workspace?.branch.name ?? t('branch')}</span>
        </div>
        <div className="user-box">
          <label>
            <span>{t('branch')}</span>
            <select
              disabled={isSwitchingBranch || session.user.branches.length <= 1}
              onChange={(event) => void handleBranchChange(event.target.value)}
              value={session.user.currentBranchId}
            >
              {session.user.branches.map((branch) => (
                <option key={branch.branchId} value={branch.branchId}>
                  {branch.code} · {branch.name}
                </option>
              ))}
            </select>
          </label>
          {languageControl}
          <strong>{session.user.fullName}</strong>
          <span>{roleLabel}</span>
          <button className="button-secondary" onClick={handleLogout} type="button">
            {t('logout')}
          </button>
        </div>
      </header>

      {error && workspace && <div className="global-alert" role="alert">{error}</div>}

      {isLoading ? (
        <LoadingWorkspace />
      ) : !workspace ? (
        <WorkspaceUnavailable
          message={error ?? t('catalogLoadFailed')}
          onRetry={() => void loadWorkspace()}
        />
      ) : completedInvoice ? (
        <CompletedSale
          invoice={completedInvoice}
          currencyDigits={digits}
          onNewBilling={resetSale}
        />
      ) : (
        <main className="pos-grid">
          <section className="workspace-panel catalog-panel">
            <div className="panel-heading">
              <div>
                <h2>{t('searchCatalog')}</h2>
                <small>{filteredCatalog.length} {itemCountLabel}</small>
              </div>
              <button className="button-secondary" onClick={() => void loadWorkspace()} type="button">
                {t('refresh')}
              </button>
            </div>

            <div className="catalog-search">
              <input
                aria-label={t('searchCatalog')}
                onChange={(event) => setSearch(event.target.value)}
                placeholder={t('searchCatalog')}
                ref={searchInputRef}
                value={search}
              />
              {search && (
                <button
                  aria-label={t('clearSearch')}
                  className="catalog-search__clear"
                  onClick={() => {
                    setSearch('');
                    searchInputRef.current?.focus();
                  }}
                  type="button"
                >
                  ×
                </button>
              )}
              <kbd>{t('searchShortcut')}</kbd>
            </div>

            <div className="filter-row" role="group" aria-label={t('searchCatalog')}>
              {([
                ['ALL', t('all')],
                ['SERVICE', t('service')],
                ['PRODUCT', t('product')],
                ['MEMBERSHIP', t('membership')],
                ['PACKAGE', t('package')],
              ] as const).map(([value, label]) => (
                <button
                  className={typeFilter === value ? 'filter-chip filter-chip--active' : 'filter-chip'}
                  key={value}
                  onClick={() => setTypeFilter(value)}
                  type="button"
                >
                  {label}
                </button>
              ))}
            </div>

            <div className="catalog-grid">
              {filteredCatalog.length === 0 ? (
                <div className="empty-state">
                  <strong>{t('noItems')}</strong>
                  {(search || typeFilter !== 'ALL') && (
                    <button
                      className="button-secondary"
                      onClick={() => {
                        setSearch('');
                        setTypeFilter('ALL');
                      }}
                      type="button"
                    >
                      {t('clearFilters')}
                    </button>
                  )}
                </div>
              ) : filteredCatalog.map((item) => {
                const unavailable = item.type === 'PRODUCT' &&
                  item.trackStock &&
                  item.availableQuantity <= 0;

                return (
                  <article
                    className={`catalog-card catalog-card--${item.type.toLowerCase()}`}
                    key={`${item.type}-${item.id}`}
                  >
                    <div>
                      <span className="catalog-card__type">{catalogTypeLabel(item.type, t)}</span>
                      <h3>{locale === 'ar' ? item.nameArabic : item.nameEnglish}</h3>
                      <p>{item.code}</p>
                    </div>
                    <strong>{formatMoney(item.unitPrice, workspace.branch.currencyCode, digits)}</strong>
                    {item.type === 'PRODUCT' && item.trackStock && (
                      <small>{unavailable ? t('outOfStock') : t('available', { quantity: item.availableQuantity })}</small>
                    )}
                    <button disabled={unavailable} onClick={() => addItem(item)} type="button">
                      {t('add')}
                    </button>
                  </article>
                );
              })}
            </div>
          </section>

          <aside className="workspace-panel cart-panel">
            <div className="panel-heading">
              <div>
                <h2>{t('cart')}</h2>
                <small>{draft.lines.length} {itemCountLabel}</small>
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

            <div className="guest-form">
              <label className={guestNameMissing ? 'field-invalid' : ''}>
                <span>{t('guestName')}</span>
                <input
                  aria-invalid={guestNameMissing}
                  onChange={(event) => setGuestName(event.target.value)}
                  value={draft.guestName}
                />
                {guestNameMissing && <small className="field-error">{t('guestNameRequired')}</small>}
              </label>
              <label>
                <span>{t('guestMobile')} · {t('optional')}</span>
                <input
                  inputMode="tel"
                  onChange={(event) => setGuestMobile(event.target.value)}
                  value={draft.guestMobile}
                />
              </label>
            </div>

            <div className="cart-lines">
              {draft.lines.length === 0 ? (
                <div className="empty-state pos-empty-cart">
                  <strong>{t('emptyCart')}</strong>
                  <small>{t('searchCatalog')}</small>
                </div>
              ) : draft.lines.map((line) => (
                <article className="cart-line" key={`${line.type}-${line.id}`}>
                  <div>
                    <strong>{locale === 'ar' ? line.nameArabic : line.nameEnglish}</strong>
                    <small>
                      {formatMoney(line.unitPrice, workspace.branch.currencyCode, digits)}
                      {' · '}
                      <b>{formatMoney(line.unitPrice * line.quantity, workspace.branch.currencyCode, digits)}</b>
                    </small>
                  </div>
                  <div className="quantity-stepper" aria-label={t('quantity')}>
                    <button
                      aria-label="Decrease quantity"
                      onClick={() => changeLineQuantity(line, line.quantity - 1)}
                      type="button"
                    >
                      −
                    </button>
                    <input
                      aria-label={t('quantity')}
                      min="1"
                      onChange={(event) => changeLineQuantity(line, Number(event.target.value))}
                      step="1"
                      type="number"
                      value={line.quantity}
                    />
                    <button
                      aria-label="Increase quantity"
                      onClick={() => changeLineQuantity(line, line.quantity + 1)}
                      type="button"
                    >
                      +
                    </button>
                  </div>
                  <button
                    aria-label={t('remove')}
                    className="cart-line__remove"
                    onClick={() => removeItem(line.id)}
                    type="button"
                  >
                    ×
                  </button>
                </article>
              ))}
            </div>

            <details className="cart-options">
              <summary>{t('discount')} · {t('saleNotes')}</summary>
              <div className={`discount-box ${discountReasonMissing ? 'field-invalid' : ''}`}>
                <h3>{t('discount')}</h3>
                <select
                  aria-label={t('discountType')}
                  onChange={(event) => setDiscount({
                    ...draft.discount,
                    calculationMethod: event.target.value === 'PERCENTAGE' ? 'PERCENTAGE' : 'AMOUNT',
                  })}
                  value={draft.discount.calculationMethod}
                >
                  <option value="AMOUNT">{t('amount')}</option>
                  <option value="PERCENTAGE">{t('percentage')}</option>
                </select>
                <input
                  aria-label={t('discountValue')}
                  min="0"
                  onChange={(event) => setDiscount({ ...draft.discount, valueText: event.target.value })}
                  placeholder={t('discountValue')}
                  type="number"
                  value={draft.discount.valueText}
                />
                <input
                  aria-invalid={discountReasonMissing}
                  aria-label={t('discountReason')}
                  onChange={(event) => setDiscount({ ...draft.discount, reason: event.target.value })}
                  placeholder={t('discountReason')}
                  value={draft.discount.reason}
                />
                {discountReasonMissing && (
                  <small className="field-error discount-box__error">{t('discountReasonRequired')}</small>
                )}
              </div>
              <label className="notes-field">
                <span>{t('saleNotes')} · {t('optional')}</span>
                <input onChange={(event) => setNotes(event.target.value)} value={draft.notes} />
              </label>
            </details>

            {!quote && (
              <button
                className="button-primary cart-calculate"
                disabled={!canRequestQuote || isQuoting}
                onClick={() => void calculateQuote()}
                type="button"
              >
                {isQuoting ? t('calculatingTotal') : t('calculateTotal')}
              </button>
            )}

            {quote && (
              <div className="quote-panel">
                <dl className="draft-stats">
                  <div><dt>{t('subtotal')}</dt><dd>{formatMoney(quote.totals.grossAmount, currency, digits)}</dd></div>
                  <div><dt>{t('discountTotal')}</dt><dd>{formatMoney(quote.totals.discountAmount, currency, digits)}</dd></div>
                  <div><dt>{t('tax')}</dt><dd>{formatMoney(quote.totals.taxAmount, currency, digits)}</dd></div>
                  <div><dt>{t('rounding')}</dt><dd>{formatMoney(quote.totals.roundingAmount, currency, digits)}</dd></div>
                  <div><dt>{t('total')}</dt><dd>{formatMoney(quote.totals.grandTotalAmount, currency, digits)}</dd></div>
                </dl>

                {quote.totals.grandTotalAmount > 0 && (
                  <div className="payment-box">
                    <span className="payment-box__label">{t('method')}</span>
                    <div className="payment-method-grid" role="group" aria-label={t('method')}>
                      {workspace.paymentMethods.map((method) => (
                        <button
                          aria-pressed={method.salonPaymentMethodId === selectedPaymentMethodId}
                          className={method.salonPaymentMethodId === selectedPaymentMethodId ? 'is-active' : ''}
                          key={method.salonPaymentMethodId}
                          onClick={() => selectPaymentMethod(method)}
                          type="button"
                        >
                          <strong>{method.name}</strong>
                          <small>{method.isCash ? t('cashTendered') : method.code}</small>
                        </button>
                      ))}
                    </div>

                    {selectedPaymentMethod?.isCash ? (
                      <label className={cashPaymentInvalid ? 'field-invalid' : ''}>
                        <span>{t('cashTendered')}</span>
                        <input
                          aria-invalid={cashPaymentInvalid}
                          min={quote.totals.grandTotalAmount}
                          onChange={(event) => setCashTendered(event.target.value)}
                          step={10 ** -digits}
                          type="number"
                          value={cashTendered}
                        />
                        <div className="cash-summary" aria-live="polite">
                          <span>{t('cashChange')}</span>
                          <strong>{formatMoney(cashChange, currency, digits)}</strong>
                        </div>
                        {cashPaymentInvalid && (
                          <small className="field-error">
                            {cashShortfall > 0
                              ? t('cashInsufficient', { amount: formatMoney(cashShortfall, currency, digits) })
                              : t('cashTenderedRequired')}
                          </small>
                        )}
                      </label>
                    ) : (
                      <label className={paymentReferenceMissing ? 'field-invalid' : ''}>
                        <span>{t('externalReference')}</span>
                        <input
                          aria-invalid={paymentReferenceMissing}
                          onChange={(event) => setExternalReference(event.target.value)}
                          value={externalReference}
                        />
                        <small>{t('externalReferenceHint')}</small>
                        {paymentReferenceMissing && (
                          <small className="field-error">{t('paymentReferenceRequired')}</small>
                        )}
                      </label>
                    )}
                  </div>
                )}

                {isPaymentReviewOpen ? (
                  <div className="payment-confirmation" role="group" aria-label={t('paymentReview')}>
                    <div>
                      <small>{t('paymentReview')}</small>
                      <strong>{formatMoney(quote.totals.grandTotalAmount, currency, digits)}</strong>
                    </div>
                    <div className="payment-confirmation__actions">
                      <button
                        className="button-secondary"
                        disabled={isCompleting}
                        onClick={() => setIsPaymentReviewOpen(false)}
                        type="button"
                      >
                        {t('cancel')}
                      </button>
                      <button
                        className="button-primary"
                        disabled={isCompleting}
                        onClick={() => void completeSale()}
                        type="button"
                      >
                        {isCompleting ? t('completingSale') : t('confirmPayment')}
                      </button>
                    </div>
                  </div>
                ) : (
                  <button
                    className="button-primary"
                    disabled={!canRequestPaymentReview}
                    onClick={requestPaymentReview}
                    type="button"
                  >
                    {t('reviewPayment')}
                  </button>
                )}
              </div>
            )}
          </aside>
        </main>
      )}
    </div>
  );
}

function LoadingWorkspace() {
  const { t } = usePosLocale();
  return (
    <main className="loading-page pos-loading-state" aria-busy="true" aria-live="polite">
      <div className="loading-spinner" aria-hidden="true" />
      <strong>{t('loadingWorkspace')}</strong>
      <div className="loading-skeleton" aria-hidden="true">
        <span />
        <span />
        <span />
      </div>
    </main>
  );
}

function WorkspaceUnavailable({ message, onRetry }: { message: string; onRetry: () => void }) {
  const { t } = usePosLocale();
  return (
    <main className="loading-page">
      <section className="workspace-error workspace-panel" role="alert">
        <span aria-hidden="true">!</span>
        <h2>{t('workspaceUnavailable')}</h2>
        <p>{message}</p>
        <button className="button-primary" onClick={onRetry} type="button">
          {t('retry')}
        </button>
      </section>
    </main>
  );
}

function CompletedSale({
  invoice,
  currencyDigits,
  onNewBilling,
}: {
  invoice: PosInvoice;
  currencyDigits: number;
  onNewBilling: () => void;
}) {
  const { locale, t } = usePosLocale();
  const cashChange = invoice.payments.reduce(
    (total, payment) => total + (payment.cashChangeReturnedAmount ?? 0),
    0,
  );

  return (
    <main className="completed-sale workspace-panel">
      <div className="completed-sale__header">
        <span className="completed-sale__check">✓</span>
        <div>
          <small>{t('saleCompleted')}</small>
          <h2>{invoice.invoice.invoiceNumber}</h2>
        </div>
      </div>

      <div className="receipt-meta">
        <div><small>{t('customer')}</small><strong>{invoice.invoice.customerDisplayName}</strong></div>
        <div><small>{t('businessDate')}</small><strong>{invoice.invoice.localBusinessDate}</strong></div>
      </div>

      <dl className="draft-stats receipt-summary">
        <div><dt>{t('status')}</dt><dd>{invoice.invoice.status}</dd></div>
        <div><dt>{t('settlement')}</dt><dd>{invoice.invoice.settlementStatus}</dd></div>
        <div><dt>{t('paidWith')}</dt><dd>{invoice.payments.map((payment) => payment.methodName).join(', ') || '—'}</dd></div>
        <div><dt>{t('subtotal')}</dt><dd>{formatMoney(invoice.totals.grossAmount, invoice.totals.currencyCode, currencyDigits)}</dd></div>
        <div><dt>{t('discountTotal')}</dt><dd>{formatMoney(invoice.totals.discountAmount, invoice.totals.currencyCode, currencyDigits)}</dd></div>
        <div><dt>{t('tax')}</dt><dd>{formatMoney(invoice.totals.taxAmount, invoice.totals.currencyCode, currencyDigits)}</dd></div>
        {cashChange > 0 && (
          <div><dt>{t('changeReturned')}</dt><dd>{formatMoney(cashChange, invoice.totals.currencyCode, currencyDigits)}</dd></div>
        )}
        <div><dt>{t('total')}</dt><dd>{formatMoney(invoice.totals.grandTotalAmount, invoice.totals.currencyCode, currencyDigits)}</dd></div>
      </dl>

      <div className="completed-sale__lines">
        {invoice.lines.map((line) => (
          <div key={`${line.type}-${line.itemId}`}>
            <span>
              <strong>{locale === 'ar' ? line.nameArabic : line.nameEnglish}</strong>
              <small>{line.quantity} × {formatMoney(line.unitPrice, invoice.totals.currencyCode, currencyDigits)}</small>
            </span>
            <strong>{formatMoney(line.totalAmount, invoice.totals.currencyCode, currencyDigits)}</strong>
          </div>
        ))}
      </div>

      <div className="completed-actions">
        <button className="button-secondary" onClick={() => window.print()} type="button">
          {t('print')}
        </button>
        <button onClick={onNewBilling} type="button">{t('newBilling')}</button>
      </div>
    </main>
  );
}

function catalogTypeLabel(
  type: PosItemType,
  t: (key: CatalogTranslationKey) => string,
): string {
  const key: CatalogTranslationKey = type === 'SERVICE'
    ? 'service'
    : type === 'PRODUCT'
      ? 'product'
      : type === 'MEMBERSHIP'
        ? 'membership'
        : 'package';
  return t(key);
}

function localizeRole(role: string, t: (key: RoleTranslationKey) => string): string {
  switch (role.toUpperCase()) {
    case 'OWNER': return t('ownerRole');
    case 'ADMIN': return t('adminRole');
    case 'BRANCH_MANAGER': return t('branchManagerRole');
    case 'RECEPTIONIST': return t('receptionistRole');
    case 'EMPLOYEE': return t('employeeRole');
    default: return role.replaceAll('_', ' ');
  }
}

function formatMoney(value: number, currency: string, digits: number): string {
  try {
    return new Intl.NumberFormat(undefined, {
      style: currency ? 'currency' : 'decimal',
      currency: currency || undefined,
      minimumFractionDigits: digits,
      maximumFractionDigits: digits,
    }).format(value);
  } catch {
    return `${currency} ${value.toFixed(digits)}`.trim();
  }
}

function createIdempotencyKey(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  return `pos-${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

function errorMessage(error: unknown, fallback: string): string {
  if (error instanceof ApiError) {
    const fieldMessage = Object.values(error.fieldErrors).flat()[0];
    return fieldMessage ?? error.message;
  }
  return error instanceof Error ? error.message : fallback;
}

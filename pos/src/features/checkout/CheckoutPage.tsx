import type { ReactNode } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosInvoice, PosSession, PosWorkspace } from '../../core/types';
import { CartIcon, SearchIcon } from '../../shared/components/PosIcons';
import { CustomerPanel } from '../customers/CustomerPanel';
import { NewCustomerModal } from '../customers/NewCustomerModal';
import { BillOptionsDialog } from '../cart/BillOptionsDialog';
import { CartPanel } from '../cart/CartPanel';
import { CatalogPanel } from '../catalog/CatalogPanel';
import { PaymentDialog } from '../payments/PaymentDialog';
import { PosSaleProvider, usePosSale } from '../sale/PosSaleProvider';
import { PosHeader } from '../shell/PosHeader';
import { PosSidebar } from '../shell/PosSidebar';
import { PrintableReceipt } from '../invoices/PrintableReceipt';
import { useCheckout } from './useCheckout';

export interface CheckoutPageProps {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
  onSwitchBranch: (branchId: string) => Promise<void>;
}

/**
 * Authenticated checkout ka composition root.
 *
 * Is file me sirf feature composition rakho. Catalog/cart/customer/payment ki
 * implementation unke feature folders me hai; API orchestration useCheckout me hai.
 */
export function CheckoutPage(props: CheckoutPageProps) {
  const branchId = props.session.user.currentBranchId || props.session.user.defaultBranchId;
  return (
    <PosSaleProvider branchId={branchId}>
      <CheckoutScreen {...props} />
    </PosSaleProvider>
  );
}

function CheckoutScreen({ languageControl, session, onLogout, onSwitchBranch }: CheckoutPageProps) {
  const { locale, t } = usePosLocale();
  const sale = usePosSale();
  const checkout = useCheckout({ session, onLogout, onSwitchBranch });

  if (checkout.isLoading) return <LoadingWorkspace />;
  if (!checkout.workspace) {
    return (
      <WorkspaceUnavailable
        message={checkout.error ?? t('catalogLoadFailed')}
        onRetry={() => void checkout.actions.loadWorkspace()}
      />
    );
  }
  if (checkout.completedInvoice) {
    return (
      <CompletedSale
        invoice={checkout.completedInvoice}
        onNewBilling={checkout.resetSale}
        session={session}
        workspace={checkout.workspace}
      />
    );
  }

  const hasDraftData = Boolean(
    checkout.draft.lines.length ||
    checkout.customer.selectedCustomer ||
    checkout.appointments.selectedAppointmentId ||
    (checkout.draft.guestName.trim() && checkout.draft.guestName.trim() !== checkout.copy.walkInCustomer) ||
    checkout.draft.guestMobile.trim() ||
    checkout.draft.notes.trim() ||
    checkout.draft.discount.valueText.trim() ||
    Object.values(checkout.cart.lineEmployeeIds).some(Boolean) ||
    Object.values(checkout.cart.lineDiscounts).some((item) => item.valueText.trim()) ||
    Object.values(checkout.cart.lineOverrides).some((item) => item.priceText.trim())
  );

  const customerPanel = (
    <CustomerPanel
      appointmentSelectRef={checkout.refs.appointmentSelectRef}
      appointments={checkout.appointments.selectableAppointments}
      canManageCustomers={checkout.canManageCustomers}
      contextNotice={checkout.customer.contextNotice}
      copy={checkout.copy}
      customerName={checkout.customer.customerName}
      customerSearch={checkout.customer.customerSearch}
      customerSearchError={checkout.customer.customerSearchError}
      customerSearchResults={checkout.customer.customerResults}
      guestMobile={checkout.draft.guestMobile}
      guestName={checkout.draft.guestName}
      hasCustomerIdentity={checkout.customer.hasCustomerIdentity}
      isLoadingAppointmentDetails={checkout.appointments.isLoadingAppointmentDetails}
      isLoadingAppointments={checkout.appointments.isLoadingAppointments}
      isOpen={checkout.customer.isOpen}
      isSearchingCustomers={checkout.customer.isSearchingCustomers}
      onAppointmentChange={(appointmentId) => void checkout.actions.selectAppointment(appointmentId)}
      onClearCustomer={checkout.customer.clearSelection}
      onGuestMobileChange={sale.setGuestMobile}
      onGuestNameChange={sale.setGuestName}
      onNewCustomer={() => checkout.customer.setIsNewCustomerOpen(true)}
      onSearchChange={checkout.customer.setCustomerSearch}
      onSelectCustomer={checkout.customer.select}
      onToggle={checkout.customer.toggle}
      selectedAppointment={checkout.selectedAppointment}
      selectedAppointmentId={checkout.appointments.selectedAppointmentId}
      selectedCustomer={checkout.customer.selectedCustomer}
      validationAttempted={checkout.validationAttempted}
    />
  );

  return (
    <div className={`modern-pos-shell enterprise-pos-shell mobile-view-${checkout.mobileView}`}>
      <PosSidebar
        copy={checkout.copy}
        isOnline={checkout.isOnline}
        onCatalog={() => checkout.shell.setMobileView('catalog')}
        onNewCustomer={() => checkout.customer.setIsNewCustomerOpen(true)}
        onOpenInvoices={checkout.shell.openInvoices}
        onOpenTools={checkout.shell.openTools}
        session={session}
        workspace={checkout.workspace}
      />

      <PosHeader
        copy={checkout.copy}
        isCompleting={checkout.isCompleting}
        isOnline={checkout.isOnline}
        isSwitchingBranch={checkout.isSwitchingBranch}
        languageControl={languageControl}
        onBranchChange={checkout.shell.changeBranch}
        onLogout={checkout.shell.logout}
        onSearchChange={checkout.catalog.setSearch}
        search={checkout.catalog.search}
        searchInputRef={checkout.refs.searchInputRef}
        session={session}
        workspace={checkout.workspace}
      />

      {checkout.error && <div className="modern-pos-alert" role="alert">{checkout.error}</div>}

      <main className="modern-pos-workspace enterprise-pos-workspace">
        <CatalogPanel
          copy={checkout.copy}
          displayCatalog={checkout.catalog.displayCatalog}
          draftLines={checkout.draft.lines}
          employees={checkout.employees}
          filteredCatalog={checkout.catalog.filteredCatalog}
          isOnline={checkout.isOnline}
          isSearchingCatalog={checkout.catalog.isSearchingCatalog}
          lastAddedItemKey={checkout.catalog.lastAddedItemKey}
          onAddItem={checkout.catalog.addItem}
          onAttachAppointment={checkout.customer.openAppointmentPicker}
          onNewCustomer={() => checkout.customer.setIsNewCustomerOpen(true)}
          onOpenTools={checkout.shell.openTools}
          onRefresh={() => void checkout.actions.loadWorkspace()}
          onSearchChange={checkout.catalog.setSearch}
          onTypeFilterChange={checkout.catalog.setTypeFilter}
          search={checkout.catalog.search}
          typeFilter={checkout.catalog.typeFilter}
          workspace={checkout.workspace}
        />

        <CartPanel
          activeLineId={checkout.cart.activeLineId}
          billOptionsLauncherRef={checkout.refs.billOptionsLauncherRef}
          billTotal={checkout.totals.billTotal}
          canAdjust={checkout.canAdjust}
          canCreateSale={checkout.canCreateSale}
          copy={checkout.copy}
          currency={checkout.totals.currency}
          customerPanel={customerPanel}
          digits={checkout.totals.digits}
          draft={checkout.draft}
          employees={checkout.employees}
          hasDraftData={hasDraftData}
          isCartOptionsOpen={checkout.billOptions.isOpen}
          isLoadingEmployees={checkout.isLoadingEmployees}
          isQuoting={checkout.isQuoting}
          lineDiscounts={checkout.cart.lineDiscounts}
          lineEmployeeIds={checkout.cart.lineEmployeeIds}
          lineOverrides={checkout.cart.lineOverrides}
          onClearLineOptions={checkout.cart.clearLineOptions}
          onLineDiscountChange={checkout.cart.setLineDiscount}
          onLineEmployeeChange={checkout.cart.setLineEmployee}
          onLineOverrideChange={checkout.cart.setLineOverride}
          onNewCustomer={() => checkout.customer.setIsNewCustomerOpen(true)}
          onOpenBillOptions={checkout.billOptions.open}
          onOpenBarcode={() => checkout.shell.openTools('barcode')}
          onOpenLineOptions={checkout.cart.setActiveLineId}
          onPay={checkout.payment.open}
          onQuantityChange={checkout.actions.changeLineQuantity}
          onRemoveLine={checkout.cart.removeCartLine}
          onReset={checkout.actions.handleReset}
          quote={checkout.quote}
          todayLocalDate={checkout.workspace.branch.todayLocalDate}
        />
      </main>

      {checkout.billOptions.isOpen && (
        <BillOptionsDialog
          billTotal={checkout.totals.billTotal}
          canAdjust={checkout.canAdjust}
          copy={checkout.copy}
          currency={checkout.totals.currency}
          digits={checkout.totals.digits}
          draft={checkout.billOptions.draft}
          error={checkout.billOptions.error}
          itemCount={checkout.draft.lines.length}
          onApply={checkout.billOptions.apply}
          onChange={checkout.billOptions.setDraft}
          onClearError={() => checkout.billOptions.setError(null)}
          onClose={checkout.billOptions.close}
          panelRef={checkout.refs.billOptionsDialogRef}
        />
      )}

      {checkout.payment.isOpen && checkout.quote && (
        <PaymentDialog
          billTotal={checkout.payment.billTotal}
          canCreateSale={checkout.canCreateSale}
          copy={checkout.copy}
          currency={checkout.totals.currency}
          digits={checkout.totals.digits}
          isCompleting={checkout.isCompleting}
          isPaymentReviewOpen={checkout.payment.isReviewOpen}
          isSplitPaymentOpen={checkout.payment.splitOpen}
          onAddPayment={checkout.payment.add}
          onAmountChange={checkout.payment.updateAmount}
          onClose={checkout.payment.close}
          onConfirm={() => void checkout.payment.confirm()}
          onMethodChange={(key, methodId) => checkout.payment.update(key, { salonPaymentMethodId: methodId })}
          onPaymentChange={checkout.payment.update}
          onRemovePayment={checkout.payment.remove}
          onRequestReview={checkout.payment.requestReview}
          onReviewBack={checkout.payment.reviewBack}
          onSplitToggle={() => checkout.payment.setSplitOpen(!checkout.payment.splitOpen)}
          onUseRemaining={checkout.payment.useRemaining}
          paymentDifference={checkout.payment.difference}
          paymentError={checkout.payment.error}
          paymentMethod={checkout.payment.method}
          paymentTotal={checkout.payment.total}
          payments={checkout.payment.payments}
          validationAttempted={checkout.validationAttempted}
          workspace={checkout.workspace}
        />
      )}

      <nav className="modern-mobile-tabs" aria-label={checkout.copy.mobileView}>
        <button aria-current={checkout.mobileView === 'catalog' ? 'page' : undefined} onClick={() => checkout.shell.setMobileView('catalog')} type="button"><SearchIcon /><span>{checkout.copy.catalog}</span></button>
        <button aria-current={checkout.mobileView === 'cart' ? 'page' : undefined} onClick={() => checkout.shell.setMobileView('cart')} type="button"><CartIcon /><span>{checkout.copy.cart}</span>{checkout.draft.lines.length > 0 && <small>{checkout.draft.lines.length}</small>}</button>
      </nav>

      {checkout.customer.isNewCustomerOpen && (
        <NewCustomerModal
          accessToken={session.accessToken}
          canManage={checkout.canManageCustomers}
          locale={locale}
          maxDate={checkout.workspace.branch.todayLocalDate}
          onClose={() => {
            checkout.customer.setIsNewCustomerOpen(false);
            checkout.customer.setPendingCustomerRequiredItem(null);
          }}
          onCreated={checkout.customer.handleCreatedCustomer}
        />
      )}
    </div>
  );
}

function LoadingWorkspace() {
  const { t } = usePosLocale();
  return <main className="loading-page pos-loading-state" aria-busy="true"><div className="loading-spinner" /><strong>{t('loadingWorkspace')}</strong></main>;
}

function WorkspaceUnavailable({ message, onRetry }: { message: string; onRetry: () => void }) {
  const { t } = usePosLocale();
  return <main className="loading-page"><section className="workspace-error workspace-panel" role="alert"><span>!</span><h2>{t('workspaceUnavailable')}</h2><p>{message}</p><button className="button-primary" onClick={onRetry} type="button">{t('retry')}</button></section></main>;
}

function CompletedSale({ invoice, onNewBilling, session, workspace }: {
  invoice: PosInvoice;
  onNewBilling: () => void;
  session: PosSession;
  workspace: PosWorkspace;
}) {
  const { locale, t } = usePosLocale();
  return (
    <main className="completed-sale workspace-panel">
      <div className="completed-sale__header"><span className="completed-sale__check">✓</span><div><small>{t('saleCompleted')}</small><h2>{invoice.invoice.invoiceNumber}</h2></div></div>
      <PrintableReceipt cashierName={session.user.fullName} invoice={invoice} locale={locale} workspace={workspace} />
      <div className="completed-actions"><button className="button-secondary" onClick={() => window.print()} type="button">{t('print')}</button><button onClick={onNewBilling} type="button">{t('newBilling')}</button></div>
    </main>
  );
}

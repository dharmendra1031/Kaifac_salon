import type { ReactNode } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosInvoice, PosSession, PosWorkspace } from '../../core/types';
import type { PosToolTab } from '../../shared/types/posOperations';
import { CustomerPanel } from '../customers/CustomerPanel';
import { NewCustomerModal } from '../customers/NewCustomerModal';
import { BillOptionsDialog } from '../cart/BillOptionsDialog';
import { CartPanel } from '../cart/CartPanel';
import { CatalogPanel } from '../catalog/CatalogPanel';
import { PaymentDialog } from '../payments/PaymentDialog';
import { usePosSale } from '../sale/PosSaleProvider';
import { PosHeader } from '../shell/PosHeader';
import { PosSidebar } from '../shell/PosSidebar';
import { PrintableReceipt } from '../invoices/PrintableReceipt';
import { useCheckout } from './useCheckout';
import { useInvoiceReport } from '../invoices/useInvoiceReport';

export interface CheckoutPageProps {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
  onOpenInvoices: () => void;
  onOpenTools: (tab: PosToolTab) => void;
  onSwitchBranch: (branchId: string) => Promise<void>;
}

/**
 * Authenticated checkout composition root.
 *
 * Keep only feature composition here. Catalog, cart, customer, and payment
 * implementations belong to their feature folders; useCheckout coordinates them.
 */
export function CheckoutPage(props: CheckoutPageProps) {
  return <CheckoutScreen {...props} />;
}

function CheckoutScreen({
  languageControl,
  session,
  onLogout,
  onOpenInvoices,
  onOpenTools,
  onSwitchBranch,
}: CheckoutPageProps) {
  const { locale, t } = usePosLocale();
  const sale = usePosSale();
  const checkout = useCheckout({
    session,
    onLogout,
    onOpenInvoices,
    onOpenTools,
    onSwitchBranch,
  });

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
      onAppointmentChange={(appointmentId) =>
        void checkout.actions.selectAppointment(appointmentId)
      }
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
        mobileView={checkout.mobileView}
        onCart={() => checkout.shell.setMobileView('cart')}
        onCatalog={() => checkout.shell.setMobileView('catalog')}
        onOpenInvoices={checkout.shell.openInvoices}
        onOpenTools={checkout.shell.openTools}
      />

      <PosHeader
        copy={checkout.copy}
        isCompleting={checkout.isCompletionLocked}
        isOnline={checkout.isOnline}
        isSwitchingBranch={checkout.isSwitchingBranch}
        languageControl={languageControl}
        onBranchChange={checkout.shell.changeBranch}
        onAttachAppointment={checkout.customer.openAppointmentPicker}
        onLogout={checkout.shell.logout}
        onNewCustomer={() => checkout.customer.setIsNewCustomerOpen(true)}
        onOpenInvoices={checkout.shell.openInvoices}
        onOpenTools={checkout.shell.openTools}
        session={session}
        workspace={checkout.workspace}
      />

      {checkout.error && (
        <div className="modern-pos-alert" role="alert">
          {checkout.error}
        </div>
      )}

      {checkout.isCompletionUncertain && (
        <div className="modern-pos-alert" role="alert">
          The sale may already be complete. Retry the saved request to confirm its outcome.
          <button
            className="button-primary"
            disabled={checkout.isCompleting}
            onClick={() => void checkout.payment.confirm()}
            type="button"
          >
            {checkout.isCompleting ? t('completingSale') : t('retry')}
          </button>
        </div>
      )}

      <main
        className="modern-pos-workspace enterprise-pos-workspace"
        inert={checkout.isCompletionLocked}
      >
        <CatalogPanel
          copy={checkout.copy}
          displayCatalog={checkout.catalog.displayCatalog}
          draftLines={checkout.draft.lines}
          employees={checkout.employees}
          filteredCatalog={checkout.catalog.filteredCatalog}
          isSearchingCatalog={checkout.catalog.isSearchingCatalog}
          lastAddedItemKey={checkout.catalog.lastAddedItemKey}
          onAddItem={checkout.catalog.addItem}
          onRefresh={() => void checkout.actions.loadWorkspace()}
          onSearchChange={checkout.catalog.setSearch}
          search={checkout.catalog.search}
          searchInputRef={checkout.refs.searchInputRef}
          onTypeFilterChange={checkout.catalog.setTypeFilter}
          typeFilter={checkout.catalog.typeFilter}
          workspace={checkout.workspace}
        />

        <CartPanel
          activeLineKey={checkout.cart.activeLineKey}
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
          hasDraftData={checkout.hasDraftData}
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
          onOpenBillOptions={checkout.billOptions.open}
          onOpenLineOptions={checkout.cart.setActiveLineKey}
          onPay={checkout.payment.open}
          onSplitPay={() => {
            checkout.payment.setSplitOpen(true);
            checkout.payment.open();
          }}
          onPayWithMethod={(methodId) => {
            const firstPayment = checkout.payment.payments[0];
            if (firstPayment) {
              checkout.payment.update(firstPayment.key, { salonPaymentMethodId: methodId });
            }
            checkout.payment.open();
          }}
          paymentMethods={checkout.workspace.paymentMethods}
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
          error={checkout.error}
          isCompleting={checkout.isCompleting}
          isLocked={checkout.payment.isLocked}
          isPaymentReviewOpen={checkout.payment.isReviewOpen}
          isSplitPaymentOpen={checkout.payment.splitOpen}
          onAddPayment={checkout.payment.add}
          onAmountChange={checkout.payment.updateAmount}
          onClose={checkout.payment.close}
          onConfirm={() => void checkout.payment.confirm()}
          onMethodChange={(key, methodId) =>
            checkout.payment.update(key, { salonPaymentMethodId: methodId })
          }
          onOpenRegister={() => {
            checkout.payment.close();
            checkout.shell.openTools('register');
          }}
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
  return (
    <main className="loading-page pos-loading-state" aria-busy="true">
      <div className="loading-spinner" />
      <strong>{t('loadingWorkspace')}</strong>
    </main>
  );
}

function WorkspaceUnavailable({ message, onRetry }: { message: string; onRetry: () => void }) {
  const { t } = usePosLocale();
  return (
    <main className="loading-page">
      <section className="workspace-error workspace-panel" role="alert">
        <span>!</span>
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
  onNewBilling,
  session,
  workspace,
}: {
  invoice: PosInvoice;
  onNewBilling: () => void;
  session: PosSession;
  workspace: PosWorkspace;
}) {
  const { locale, t } = usePosLocale();
  const { isOpeningReport, reportError, openInvoiceReport } = useInvoiceReport(session.accessToken);
  return (
    <main className="completed-sale workspace-panel">
      <div className="completed-sale__header">
        <span className="completed-sale__check">✓</span>
        <div>
          <small>{t('saleCompleted')}</small>
          <h2>{invoice.invoice.invoiceNumber}</h2>
        </div>
      </div>
      <PrintableReceipt
        cashierName={session.user.fullName}
        invoice={invoice}
        locale={locale}
        workspace={workspace}
      />
      {reportError && (
        <p className="global-alert" role="alert">
          {reportError}
        </p>
      )}
      <div className="completed-actions">
        {/* <button className="button-secondary" onClick={() => window.print()} type="button">
          {t('print')}
        </button> */}
        <button
          className="button-secondary"
          disabled={isOpeningReport}
          onClick={() => void openInvoiceReport(invoice.invoice.id)}
          type="button"
        >
          {isOpeningReport ? 'Preparing PDF...' : t('print')}
        </button>
        <button onClick={onNewBilling} type="button">
          {t('newBilling')}
        </button>
      </div>
    </main>
  );
}

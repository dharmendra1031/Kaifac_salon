import { useState, type ReactNode } from 'react';
import { posToolsTranslations } from '../../core/i18n';
import { usePosLocale } from '../../core/locale';
import type { PosSession } from '../../core/types';
import type { PosOpenRequest, PosToolTab } from '../../shared/types/posOperations';
import { CheckoutPage } from '../checkout/CheckoutPage';
import { useHeldBills } from '../held-bills/useHeldBills';
import { InvoiceHistory } from '../invoices/InvoiceHistory';
import { PosSaleProvider } from '../sale/PosSaleProvider';
import { PosTools } from '../tools/PosTools';

/**
 * Single authenticated POS composition root.
 *
 * Checkout, invoices and operational tools are siblings. A feature must not
 * render another top-level feature just to make it available on screen.
 */
export function PosApplicationShell({
  languageControl,
  session,
  onLogout,
  onSwitchBranch,
}: {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
  onSwitchBranch: (branchId: number) => Promise<void>;
}) {
  const branchId = session.user.currentBranchId || session.user.defaultBranchId;
  const posNo = session.user.branches.find((branch) => branch.branchId === branchId)?.posNo ?? 1;

  const saleSessionKey = `${session.user.salonId}:${session.user.userId}:${branchId}:${posNo}`;
  return (
    <PosSaleProvider
      key={saleSessionKey}
      accessToken={session.accessToken}
      branchId={branchId}
      posNo={posNo}
    >
      <PosApplicationContent
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onSwitchBranch={onSwitchBranch}
      />
    </PosSaleProvider>
  );
}

function PosApplicationContent({
  languageControl,
  session,
  onLogout,
  onSwitchBranch,
}: {
  languageControl: ReactNode;
  session: PosSession;
  onLogout: () => void;
  onSwitchBranch: (branchId: number) => Promise<void>;
}) {
  const { locale } = usePosLocale();
  const branchId = session.user.currentBranchId || session.user.defaultBranchId;
  const heldBills = useHeldBills(session, branchId, posToolsTranslations[locale]);
  const [invoiceOpenSequence, setInvoiceOpenSequence] = useState(0);
  const [toolsOpenRequest, setToolsOpenRequest] = useState<PosOpenRequest<PosToolTab> | null>(null);

  const openInvoices = () => setInvoiceOpenSequence((sequence) => sequence + 1);
  const openTools = (target: PosToolTab) => {
    setToolsOpenRequest((request) => ({ sequence: (request?.sequence ?? 0) + 1, target }));
  };

  return (
    <>
      <CheckoutPage
        heldBills={heldBills}
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onOpenInvoices={openInvoices}
        onOpenTools={openTools}
        onSwitchBranch={(nextBranchId) => onSwitchBranch(Number(nextBranchId))}
      />
      <InvoiceHistory openSequence={invoiceOpenSequence} session={session} />
      <PosTools heldBills={heldBills} openRequest={toolsOpenRequest} session={session} />
    </>
  );
}

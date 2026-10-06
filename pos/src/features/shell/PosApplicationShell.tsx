import { useState, type ReactNode } from 'react';
import type { PosSession } from '../../core/types';
import type { PosOpenRequest, PosToolTab } from '../../shared/types/posOperations';
import { CheckoutPage } from '../checkout/CheckoutPage';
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
  const switchBranch = (branchId: string) => onSwitchBranch(Number(branchId));
  const [invoiceOpenSequence, setInvoiceOpenSequence] = useState(0);
  const [toolsOpenRequest, setToolsOpenRequest] = useState<PosOpenRequest<PosToolTab> | null>(null);

  const openInvoices = () => setInvoiceOpenSequence((sequence) => sequence + 1);
  const openTools = (target: PosToolTab) => {
    setToolsOpenRequest((request) => ({ sequence: (request?.sequence ?? 0) + 1, target }));
  };

  return (
    <PosSaleProvider
      key={saleSessionKey}
      accessToken={session.accessToken}
      branchId={branchId}
      posNo={posNo}
    >
      <CheckoutPage
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onOpenInvoices={openInvoices}
        onOpenTools={openTools}
        onSwitchBranch={switchBranch}
      />
      <InvoiceHistory openSequence={invoiceOpenSequence} session={session} />
      <PosTools openRequest={toolsOpenRequest} session={session} />
    </PosSaleProvider>
  );
}

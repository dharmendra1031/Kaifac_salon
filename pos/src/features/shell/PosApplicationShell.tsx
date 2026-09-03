import type { ReactNode } from 'react';
import type { PosSession } from '../../core/types';
import { CheckoutPage } from '../checkout/CheckoutPage';
import { InvoiceHistory } from '../invoices/InvoiceHistory';
import { PosFullStateBridge } from '../sale/PosFullStateBridge';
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
  const switchBranch = (branchId: string) => onSwitchBranch(Number(branchId));

  return (
    <>
      <CheckoutPage
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onSwitchBranch={switchBranch}
      />
      <InvoiceHistory session={session} />
      <PosTools session={session} />
      <PosFullStateBridge session={session} />
    </>
  );
}

import type { ReactNode } from 'react';
import type { PosSession } from '../../core/types';
import { InvoiceHistory } from '../invoices/InvoiceHistory';
import { PosFullStateBridge } from '../sale/PosFullStateBridge';
import { PosTools } from '../tools/PosTools';

/**
 * Authenticated POS composition root.
 *
 * Feature shells are composed here instead of nesting operational modules inside
 * each other. InvoiceHistory still hosts checkout for compatibility today; that
 * final legacy dependency is isolated to the invoice module and will be removed
 * without changing the tools/register/barcode/benefits ownership.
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
  return (
    <>
      <InvoiceHistory
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onSwitchBranch={(branchId) => onSwitchBranch(Number(branchId))}
      />
      <PosTools session={session} />
      <PosFullStateBridge session={session} />
    </>
  );
}

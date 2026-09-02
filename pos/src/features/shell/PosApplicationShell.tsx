import type { ReactNode } from 'react';
import type { PosSession } from '../../core/types';
import { PosFullStateBridge } from '../sale/PosFullStateBridge';
import { PosTools } from '../tools/PosTools';

/**
 * The single composition root for the authenticated POS.
 *
 * PosTools owns the checkout, invoice-history and operational tools UI.
 * PosFullStateBridge keeps external POS events synchronized with the sale draft.
 * Historical PhaseSix/PhaseSeven pass-through wrappers are intentionally not
 * part of the active render path.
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
      <PosTools
        languageControl={languageControl}
        session={session}
        onLogout={onLogout}
        onSwitchBranch={(branchId) => onSwitchBranch(Number(branchId))}
      />
      <PosFullStateBridge session={session} />
    </>
  );
}

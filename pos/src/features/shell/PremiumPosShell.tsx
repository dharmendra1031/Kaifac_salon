import type { ReactNode } from 'react';
import type { PosSession } from '../../core/types';
import { PhaseThreePosShell } from './PhaseThreePosShell';

export function PremiumPosShell({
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
    <PhaseThreePosShell
      languageControl={languageControl}
      session={session}
      onLogout={onLogout}
      onSwitchBranch={onSwitchBranch}
    />
  );
}

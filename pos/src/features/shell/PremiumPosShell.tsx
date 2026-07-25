import type { ReactNode } from 'react';
import type { PosSession } from '../../core/types';
import { PhaseSevenPosShell } from './PhaseSevenPosShell';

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
    <PhaseSevenPosShell
      languageControl={languageControl}
      session={session}
      onLogout={onLogout}
      onSwitchBranch={onSwitchBranch}
    />
  );
}

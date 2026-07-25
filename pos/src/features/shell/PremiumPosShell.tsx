import type { ReactNode } from 'react';
import type { PosSession } from '../../core/types';
import { PhaseFivePosShell } from './PhaseFivePosShell';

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
    <PhaseFivePosShell
      languageControl={languageControl}
      session={session}
      onLogout={onLogout}
      onSwitchBranch={onSwitchBranch}
    />
  );
}

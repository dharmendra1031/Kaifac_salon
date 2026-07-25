import type { ReactNode } from 'react';
import type { PosSession } from '../../core/types';
import { PosShell } from './PosShell';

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
    <PosShell
      languageControl={languageControl}
      session={session}
      onLogout={onLogout}
      onSwitchBranch={onSwitchBranch}
    />
  );
}

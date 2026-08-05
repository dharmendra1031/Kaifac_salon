import type { PosSession } from '../../core/types';
import { clearStoredPosDraft } from './PosSaleProvider';

const scopedStoragePrefixes = [
  'kaifac:pos:held-bills:',
  'kaifac:pos:held-ui:',
  'kaifac:pos:pending-hold-ui:',
  'kaifac:pos:pending-restore-ui:',
] as const;

export function clearPosPrivateData(session: PosSession): void {
  const branchIds = new Set<string>([
    session.user.currentBranchId,
    session.user.defaultBranchId,
    ...session.user.branches.map((branch) => branch.branchId),
  ]);

  for (const branchId of branchIds) {
    if (!branchId) continue;
    clearStoredPosDraft(branchId);
    const scopeKey = `${session.user.salonId}:${branchId}`;
    for (const prefix of scopedStoragePrefixes) {
      removeLocalStorage(`${prefix}${scopeKey}`);
    }
  }
}

function removeLocalStorage(key: string): void {
  try {
    window.localStorage.removeItem(key);
  } catch {
    // Logout must continue when browser storage is unavailable.
  }
}

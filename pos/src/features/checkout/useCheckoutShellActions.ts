import { useState } from 'react';
import { errorMessage } from '../../shared/utils/errors';

interface UseCheckoutShellActionsOptions {
  currentBranchId: number;
  hasDraftData: boolean;
  isCompletionLocked: boolean;
  persistDraft: () => Promise<void>;
  onLogout: () => void;
  onSwitchBranch: (branchId: string) => Promise<void>;
  setError: (value: string | null) => void;
  switchBranchDraftConfirm: string;
  switchBranchFailed: string;
}

/** Owns branch-switch/logout guards for the active checkout session. */
export function useCheckoutShellActions({
  currentBranchId,
  hasDraftData,
  isCompletionLocked,
  persistDraft,
  onLogout,
  onSwitchBranch,
  setError,
  switchBranchDraftConfirm,
  switchBranchFailed,
}: UseCheckoutShellActionsOptions) {
  const [isSwitchingBranch, setIsSwitchingBranch] = useState(false);

  async function changeBranch(branchId: string) {
    const nextBranchId = Number(branchId);

    if (
      !Number.isSafeInteger(nextBranchId) ||
      nextBranchId <= 0 ||
      nextBranchId === currentBranchId ||
      isSwitchingBranch ||
      isCompletionLocked
    ) {
      return;
    }

    if (!window.confirm(switchBranchDraftConfirm)) {
      return;
    }

    setIsSwitchingBranch(true);
    setError(null);

    try {
      // Empty cart bhi persist karo, taaki cleared items wapas restore na hon.
      await persistDraft();
      await onSwitchBranch(branchId);
    } catch (caught: unknown) {
      setError(errorMessage(caught, switchBranchFailed));
    } finally {
      setIsSwitchingBranch(false);
    }
  }

  async function logout() {
    // Financial request ka result uncertain ho to session unmount nahi karte. Same
    // idempotent request resolve hone ke baad hi cashier session change ho sakta hai.
    if (isCompletionLocked) return;
    if (hasDraftData) await persistDraft();
    onLogout();
  }

  return { changeBranch, isSwitchingBranch, logout };
}

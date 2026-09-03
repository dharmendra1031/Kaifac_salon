import { useState } from 'react';
import { errorMessage } from '../../shared/utils/errors';

interface UseCheckoutShellActionsOptions {
  currentBranchId: number;
  hasDraftData: boolean;
  isCompleting: boolean;
  logoutDraftConfirm: string;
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
  isCompleting,
  logoutDraftConfirm,
  onLogout,
  onSwitchBranch,
  setError,
  switchBranchDraftConfirm,
  switchBranchFailed,
}: UseCheckoutShellActionsOptions) {
  const [isSwitchingBranch, setIsSwitchingBranch] = useState(false);

  async function changeBranch(branchId: string) {
    if (
      !branchId ||
      Number(branchId) === currentBranchId ||
      isSwitchingBranch ||
      isCompleting
    ) {
      return;
    }
    if (hasDraftData && !window.confirm(switchBranchDraftConfirm)) return;

    setIsSwitchingBranch(true);
    setError(null);
    try {
      await onSwitchBranch(branchId);
    } catch (caught: unknown) {
      setError(errorMessage(caught, switchBranchFailed));
    } finally {
      setIsSwitchingBranch(false);
    }
  }

  function logout() {
    if (hasDraftData && !window.confirm(logoutDraftConfirm)) return;
    onLogout();
  }

  return { changeBranch, isSwitchingBranch, logout };
}

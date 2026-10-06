import { useEffect, useRef, useState } from 'react';
import type { PosSession, PosWorkspace } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';

export type CashRegisterSession = {
  id: number;
  openedAtUtc: string;
  openingFloatAmount: number;
  status: string;
  expectedCashAmount: number | null;
  declaredCashAmount: number | null;
  varianceAmount: number | null;
  approvalStatus: string;
};

export type PendingCashRegisterVariance = {
  id: number;
  branchId: number;
  cashierUserId: number;
  cashierName: string;
  businessDate: string;
  openedAtUtc: string;
  closedAtUtc: string;
  expectedCashAmount: number;
  declaredCashAmount: number;
  varianceAmount: number;
};

export function useRegister({
  active,
  branchId,
  session,
}: {
  active: boolean;
  branchId: number;
  session: PosSession;
}) {
  const canApproveVariance = session.user.permissions.includes('pos.void');
  const [registerSession, setRegisterSession] = useState<CashRegisterSession | null>(null);
  const [cashRegisterRequired, setCashRegisterRequired] = useState(true);
  const [pendingVariances, setPendingVariances] = useState<PendingCashRegisterVariance[]>([]);
  const [amount, setAmount] = useState('');
  const [isBusy, setIsBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const contextVersion = useRef(0);
  const mutationLock = useRef(false);

  useEffect(() => {
    contextVersion.current += 1;
    mutationLock.current = false;
    setRegisterSession(null);
    setCashRegisterRequired(true);
    setPendingVariances([]);
    setAmount('');
    setError(null);
    setNotice(null);
    setIsBusy(false);
  }, [branchId, session.accessToken]);

  useEffect(() => {
    if (!active) return;

    const version = contextVersion.current;
    let mounted = true;
    setIsBusy(true);
    setError(null);

    Promise.all([
      apiRequest<CashRegisterSession | null>(
        `/api/pos/register/current?branchId=${encodeURIComponent(branchId)}`,
        {},
        session.accessToken,
      ),
      canApproveVariance
        ? apiRequest<PendingCashRegisterVariance[]>(
            `/api/pos/register/variance/pending?branchId=${encodeURIComponent(branchId)}`,
            {},
            session.accessToken,
          )
        : Promise.resolve([]),
      apiRequest<PosWorkspace>(
        `/api/pos/workspace?branchId=${encodeURIComponent(branchId)}`,
        {},
        session.accessToken,
      ),
    ])
      .then(([current, pending, workspace]) => {
        if (!mounted || contextVersion.current !== version) return;
        setRegisterSession(current);
        setPendingVariances(pending);
        setCashRegisterRequired(workspace.branch.cashRegisterRequired);
      })
      .catch((caught: unknown) => {
        if (!mounted || contextVersion.current !== version) return;
        setError(errorMessage(caught, 'Unable to load cash register.'));
      })
      .finally(() => {
        if (mounted && contextVersion.current === version) setIsBusy(false);
      });

    return () => {
      mounted = false;
    };
  }, [active, branchId, canApproveVariance, session.accessToken]);

  async function submit() {
    if (mutationLock.current) return;
    if (!cashRegisterRequired && !registerSession) {
      setError('Cash registers are disabled for this branch.');
      return;
    }

    const parsedAmount = Number(amount);
    if (!Number.isFinite(parsedAmount) || parsedAmount < 0) {
      setError('Enter a valid non-negative cash amount.');
      return;
    }

    mutationLock.current = true;
    const version = contextVersion.current;
    setIsBusy(true);
    setError(null);
    setNotice(null);
    try {
      const path = registerSession ? '/api/pos/register/close' : '/api/pos/register/open';
      const body = registerSession
        ? { branchId, declaredCashAmount: parsedAmount }
        : { branchId, openingFloatAmount: parsedAmount };
      const result = await apiRequest<CashRegisterSession>(
        path,
        {
          method: 'POST',
          body: JSON.stringify(body),
        },
        session.accessToken,
      );
      if (contextVersion.current !== version) return;

      setRegisterSession(result.status === 'OPEN' ? result : null);
      setAmount('');
      setNotice(
        result.status === 'OPEN'
          ? 'Cash register opened.'
          : result.approvalStatus === 'PENDING'
            ? `Register closed with variance ${result.varianceAmount ?? 0}; manager approval is required.`
            : 'Cash register closed and reconciled.',
      );
    } catch (caught: unknown) {
      if (contextVersion.current === version) {
        setError(errorMessage(caught, 'Unable to update cash register.'));
      }
    } finally {
      mutationLock.current = false;
      if (contextVersion.current === version) setIsBusy(false);
    }
  }

  async function approveVariance(sessionId: number, reason: string) {
    if (!canApproveVariance || mutationLock.current) return false;
    const normalizedReason = reason.trim();
    if (!normalizedReason) {
      setError('Enter an approval reason.');
      return false;
    }

    mutationLock.current = true;
    const version = contextVersion.current;
    setIsBusy(true);
    setError(null);
    setNotice(null);
    try {
      await apiRequest<CashRegisterSession>(
        '/api/pos/register/variance/approve',
        {
          method: 'POST',
          body: JSON.stringify({ sessionId, reason: normalizedReason }),
        },
        session.accessToken,
      );
      if (contextVersion.current !== version) return false;

      setPendingVariances((current) => current.filter((item) => item.id !== sessionId));
      setNotice('Register variance approved.');
      return true;
    } catch (caught: unknown) {
      if (contextVersion.current === version) {
        setError(errorMessage(caught, 'Unable to approve register variance.'));
      }
      return false;
    } finally {
      mutationLock.current = false;
      if (contextVersion.current === version) setIsBusy(false);
    }
  }

  return {
    cashRegisterRequired,
    amount,
    approveVariance,
    canApproveVariance,
    error,
    isBusy,
    notice,
    pendingVariances,
    registerSession,
    setAmount,
    submit,
  };
}

function errorMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback;
}

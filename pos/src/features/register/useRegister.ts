import { useEffect, useState } from 'react';
import type { PosSession } from '../../core/types';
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

export function useRegister({
  active,
  branchId,
  session,
}: {
  active: boolean;
  branchId: number;
  session: PosSession;
}) {
  const [registerSession, setRegisterSession] = useState<CashRegisterSession | null>(null);
  const [amount, setAmount] = useState('');
  const [isBusy, setIsBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  useEffect(() => {
    setRegisterSession(null);
    setAmount('');
    setError(null);
    setNotice(null);
  }, [branchId]);

  useEffect(() => {
    if (!active) return;
    let mounted = true;
    setIsBusy(true);
    apiRequest<CashRegisterSession | null>(
      `/api/pos/register/current?branchId=${encodeURIComponent(branchId)}`,
      {},
      session.accessToken,
    )
      .then((result) => {
        if (mounted) setRegisterSession(result);
      })
      .catch((caught: unknown) => {
        if (mounted) setError(errorMessage(caught, 'Unable to load cash register.'));
      })
      .finally(() => {
        if (mounted) setIsBusy(false);
      });
    return () => {
      mounted = false;
    };
  }, [active, branchId, session.accessToken]);

  async function submit() {
    const parsedAmount = Number(amount);
    if (!Number.isFinite(parsedAmount) || parsedAmount < 0) {
      setError('Enter a valid non-negative cash amount.');
      return;
    }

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
      setError(errorMessage(caught, 'Unable to update cash register.'));
    } finally {
      setIsBusy(false);
    }
  }

  return { amount, error, isBusy, notice, registerSession, setAmount, submit };
}

function errorMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback;
}

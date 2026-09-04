import { useEffect, useState } from 'react';
import type { PosLocale } from '../../core/locale';
import type { PosOperationsCopy } from '../../shared/types/posOperations';
import type { CashRegisterSession, PendingCashRegisterVariance } from './useRegister';

export function RegisterPanel({
  amount,
  canApproveVariance,
  canManageRegister,
  copy,
  isBusy,
  locale,
  onAmountChange,
  onApproveVariance,
  onSubmit,
  pendingVariances,
  registerSession,
}: {
  amount: string;
  canApproveVariance: boolean;
  canManageRegister: boolean;
  copy: PosOperationsCopy;
  isBusy: boolean;
  locale: PosLocale;
  onAmountChange: (value: string) => void;
  onApproveVariance: (sessionId: number, reason: string) => Promise<boolean>;
  onSubmit: () => void;
  pendingVariances: PendingCashRegisterVariance[];
  registerSession: CashRegisterSession | null;
}) {
  const [selectedVarianceId, setSelectedVarianceId] = useState<number | null>(null);
  const [approvalReason, setApprovalReason] = useState('');
  const selectedVariance = pendingVariances.find((item) => item.id === selectedVarianceId) ?? null;

  useEffect(() => {
    if (selectedVarianceId !== null && !selectedVariance) {
      setSelectedVarianceId(null);
      setApprovalReason('');
    }
  }, [selectedVariance, selectedVarianceId]);

  async function approveSelectedVariance() {
    if (!selectedVariance) return;
    const approved = await onApproveVariance(selectedVariance.id, approvalReason);
    if (approved) {
      setSelectedVarianceId(null);
      setApprovalReason('');
    }
  }

  return (
    <section className="pos-tool-panel">
      <div className="pos-tool-heading">
        <div>
          <h3>
            {canManageRegister
              ? registerSession
                ? 'Open cash register'
                : 'Start cash register'
              : 'Cash register'}
          </h3>
          <small>
            {canManageRegister
              ? registerSession
                ? `Opened ${formatDateTime(registerSession.openedAtUtc, locale)} · Float ${registerSession.openingFloatAmount}`
                : 'One open register is allowed per cashier and branch.'
              : 'Register opening and closing requires sale permission.'}
          </small>
        </div>
      </div>

      {canManageRegister && (
        <>
          <form
            className="barcode-form"
            onSubmit={(event) => {
              event.preventDefault();
              onSubmit();
            }}
          >
            <label>
              <span>{registerSession ? 'Declared cash at close' : 'Opening float'}</span>
              <input
                disabled={isBusy}
                inputMode="decimal"
                min="0"
                onChange={(event) => onAmountChange(event.target.value)}
                step="0.001"
                type="number"
                value={amount}
              />
            </label>
            <button className="button-primary" disabled={isBusy || !amount} type="submit">
              {isBusy ? copy.loading : registerSession ? 'Close register' : 'Open register'}
            </button>
          </form>

          {registerSession && (
            <small className="pos-tool-help">
              Expected cash = opening float + cash received − cash change − cash refunds. Any variance
              must be approved by a manager.
            </small>
          )}
        </>
      )}

      {canApproveVariance && (
        <section className="benefit-group">
          <div className="pos-tool-heading">
            <div>
              <h3>Pending variance approvals</h3>
              <small>Review another cashier's closed register before approval.</small>
            </div>
            <strong>{pendingVariances.length}</strong>
          </div>

          {pendingVariances.length === 0 ? (
            <div className="empty-state">
              <strong>No register variances are awaiting your approval.</strong>
            </div>
          ) : (
            <div className="benefit-customer-results">
              {pendingVariances.map((item) => (
                <button
                  aria-pressed={selectedVarianceId === item.id}
                  disabled={isBusy}
                  key={item.id}
                  onClick={() => {
                    setSelectedVarianceId(item.id);
                    setApprovalReason('');
                  }}
                  type="button"
                >
                  <strong>{item.cashierName}</strong>
                  <small>
                    {item.businessDate} · Expected {formatAmount(item.expectedCashAmount)} · Declared{' '}
                    {formatAmount(item.declaredCashAmount)}
                  </small>
                  <small>Variance {formatSignedAmount(item.varianceAmount)}</small>
                </button>
              ))}
            </div>
          )}

          {selectedVariance && (
            <form
              className="barcode-form"
              onSubmit={(event) => {
                event.preventDefault();
                void approveSelectedVariance();
              }}
            >
              <label>
                <span>Manager approval reason</span>
                <input
                  disabled={isBusy}
                  maxLength={500}
                  onChange={(event) => setApprovalReason(event.target.value)}
                  placeholder="Example: Drawer recount verified with cashier"
                  required
                  value={approvalReason}
                />
              </label>
              <button
                className="button-primary"
                disabled={isBusy || !approvalReason.trim()}
                type="submit"
              >
                {isBusy ? copy.loading : 'Approve variance'}
              </button>
            </form>
          )}
        </section>
      )}
    </section>
  );
}

function formatDateTime(value: string, locale: PosLocale): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return new Intl.DateTimeFormat(numberLocale(locale), {
    dateStyle: 'medium',
    timeStyle: 'short',
  }).format(date);
}

function formatAmount(value: number): string {
  return Number.isFinite(value) ? value.toLocaleString(undefined, { maximumFractionDigits: 4 }) : '—';
}

function formatSignedAmount(value: number): string {
  if (!Number.isFinite(value)) return '—';
  const prefix = value > 0 ? '+' : '';
  return `${prefix}${formatAmount(value)}`;
}

function numberLocale(locale: PosLocale): string {
  if (locale === 'ar') return 'ar';
  if (locale === 'hi') return 'hi-IN';
  return 'en-GB';
}

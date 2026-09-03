import type { PosLocale } from '../../core/locale';
import type { PosOperationsCopy } from '../../shared/types/posOperations';
import type { CashRegisterSession } from './useRegister';

export function RegisterPanel({
  amount,
  copy,
  isBusy,
  locale,
  onAmountChange,
  onSubmit,
  registerSession,
}: {
  amount: string;
  copy: PosOperationsCopy;
  isBusy: boolean;
  locale: PosLocale;
  onAmountChange: (value: string) => void;
  onSubmit: () => void;
  registerSession: CashRegisterSession | null;
}) {
  return (
    <section className="phase-five-panel pos-tool-panel">
      <div className="phase-five-section-heading">
        <div>
          <h3>{registerSession ? 'Open cash register' : 'Start cash register'}</h3>
          <small>
            {registerSession
              ? `Opened ${formatDateTime(registerSession.openedAtUtc, locale)} · Float ${registerSession.openingFloatAmount}`
              : 'One open register is allowed per cashier and branch.'}
          </small>
        </div>
      </div>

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
        <small className="phase-five-help">
          Expected cash = opening float + cash received − cash change − cash refunds. Any variance must be approved by a manager.
        </small>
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

function numberLocale(locale: PosLocale): string {
  if (locale === 'ar') return 'ar';
  if (locale === 'hi') return 'hi-IN';
  return 'en-GB';
}

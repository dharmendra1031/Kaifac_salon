import { useEffect, useRef, useState, type ReactNode } from 'react';
import { posToolsTranslations } from '../../core/i18n';
import { usePosLocale } from '../../core/locale';
import type { PosSession, PosWorkspace } from '../../core/types';
import { CalendarIcon, ChevronIcon, CustomerIcon } from '../../shared/components/PosIcons';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';
import type { PosToolTab } from '../../shared/types/posOperations';
import { formatPosBusinessDate } from '../../shared/utils/formatters';

export interface PosHeaderProps {
  appointmentsEnabled: boolean;
  copy: CheckoutCopy;
  isCompleting: boolean;
  billReference: string | null;
  lastInvoiceNumber: string | null;
  lastInvoiceError: boolean;
  isOnline: boolean;
  isSwitchingBranch: boolean;
  languageControl: ReactNode;
  onBranchChange: (branchId: string) => Promise<void>;
  onAttachAppointment: () => void;
  onLogout: () => void;
  onNewCustomer: () => void;
  onOpenInvoices: () => void;
  onOpenTools: (tab: PosToolTab) => void;
  session: PosSession;
  workspace: PosWorkspace;
}

/**
 * POS top header ka single visual owner.
 * Search, quick actions aur profile-only settings yahin compose hote hain.
 */
export function PosHeader({
  appointmentsEnabled,
  copy,
  isCompleting,
  billReference,
  lastInvoiceNumber,
  lastInvoiceError,
  isOnline,
  isSwitchingBranch,
  languageControl,
  onBranchChange,
  onAttachAppointment,
  onLogout,
  onNewCustomer,
  onOpenInvoices,
  onOpenTools,
  session,
  workspace,
}: PosHeaderProps) {
  const { locale, t } = usePosLocale();
  const toolsCopy = posToolsTranslations[locale];
  const [isProfileOpen, setIsProfileOpen] = useState(false);
  const profileRef = useRef<HTMLDivElement>(null);
  const cashierInitials = session.user.fullName
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0])
    .join('')
    .toUpperCase();

  useEffect(() => {
    if (!isProfileOpen) return;

    const closeProfile = (event: MouseEvent | KeyboardEvent) => {
      if (event instanceof KeyboardEvent && event.key !== 'Escape') return;
      if (event instanceof MouseEvent && profileRef.current?.contains(event.target as Node)) return;
      setIsProfileOpen(false);
    };

    document.addEventListener('mousedown', closeProfile);
    document.addEventListener('keydown', closeProfile);
    return () => {
      document.removeEventListener('mousedown', closeProfile);
      document.removeEventListener('keydown', closeProfile);
    };
  }, [isProfileOpen]);

  const branchDisabled = isSwitchingBranch || isCompleting || session.user.branches.length <= 1;

  return (
    <header className="modern-pos-header enterprise-pos-header">
      <div className="figma-pos-title">
        <span aria-hidden="true">&#9986;</span>
        <div>
          <strong>{workspace.branch.salonName || 'Salon POS'}</strong>
          <small>{workspace.branch.name}</small>
        </div>
      </div>
      <div className="pos-header-meta">
        <span>
          <small>POS No.</small>
          <strong>{workspace.branch.posNo}</strong>
        </span>
        <span>
          <small>Bill Ref</small>
          <strong>{billReference ?? copy.newSale}</strong>
        </span>
        <span className="pos-header-meta__last-invoice">
          <small>{copy.lastInvoiceToday}</small>
          <strong>{lastInvoiceError ? '—' : (lastInvoiceNumber ?? copy.noInvoiceToday)}</strong>
        </span>
        <span>
          <small>{t('date')}</small>
          <strong>{formatPosBusinessDate(workspace.branch.todayLocalDate)}</strong>
        </span>
      </div>

      <div className="pos-header-actions" aria-label={copy.quickActions}>
        {appointmentsEnabled && (
          <button onClick={onAttachAppointment} title={copy.attachAppointment} type="button">
            <CalendarIcon />
            <span>{copy.attachAppointment}</span>
          </button>
        )}
        <button onClick={onNewCustomer} title={copy.newCustomer} type="button">
          <CustomerIcon />
          <span>{copy.newCustomer}</span>
        </button>
        <button
          aria-controls="pos-invoice-history-dialog"
          aria-haspopup="dialog"
          onClick={onOpenInvoices}
          title={t('invoiceHistory')}
          type="button"
        >
          <InvoiceIcon />
          <span>{copy.invoices}</span>
        </button>
        <button
          aria-controls="pos-tools-dialog"
          aria-haspopup="dialog"
          onClick={() => onOpenTools('held')}
          title={toolsCopy.tools}
          type="button"
        >
          <ToolsIcon />
          <span>{toolsCopy.tools}</span>
        </button>
      </div>

      <div className="modern-pos-session">
        <span className={`figma-pos-sync ${isOnline ? 'is-online' : 'is-offline'}`} role="status">
          <i aria-hidden="true" />
          {isOnline ? copy.online : copy.offline}
        </span>

        <div className="enterprise-profile" ref={profileRef}>
          <button
            aria-controls="enterprise-profile-menu"
            aria-expanded={isProfileOpen}
            aria-haspopup="true"
            aria-label={`${t('cashierProfile')}: ${session.user.fullName}`}
            className="enterprise-profile__trigger"
            onClick={() => setIsProfileOpen((current) => !current)}
            type="button"
          >
            <span>{cashierInitials || 'K'}</span>
            <div>
              <strong>{session.user.fullName}</strong>
              <small>
                {session.user.roles.join(' · ') || session.user.userType.replaceAll('_', ' ')}
              </small>
            </div>
            <ChevronIcon />
          </button>

          {isProfileOpen && (
            <section
              aria-label={t('cashierProfile')}
              className="enterprise-profile__menu"
              id="enterprise-profile-menu"
            >
              <div>
                <small>{copy.cashier}</small>
                <strong>{session.user.fullName}</strong>
                <span>{session.user.email}</span>
              </div>

              <div className="enterprise-profile__settings">
                <div
                  className={`enterprise-profile__network ${isOnline ? 'is-online' : 'is-offline'}`}
                  role="status"
                >
                  <span aria-hidden="true" />
                  <strong>{isOnline ? copy.online : copy.offline}</strong>
                  <small>{formatPosBusinessDate(workspace.branch.todayLocalDate)}</small>
                </div>

                <label>
                  <span>{t('branch')}</span>
                  <select
                    disabled={branchDisabled}
                    onChange={(event) => void onBranchChange(event.target.value)}
                    value={session.user.currentBranchId}
                  >
                    {session.user.branches.map((branch) => (
                      <option key={branch.branchId} value={branch.branchId}>
                        {branch.code} · {branch.name} · POS No. {branch.posNo}
                      </option>
                    ))}
                  </select>
                </label>

                <div className="enterprise-profile__language">{languageControl}</div>
              </div>

              <button disabled={isCompleting} onClick={onLogout} type="button">
                {t('logout')}
              </button>
            </section>
          )}
        </div>
      </div>
    </header>
  );
}

function InvoiceIcon() {
  return (
    <svg aria-hidden="true" focusable="false" viewBox="0 0 24 24" width="18" height="18">
      <path
        d="M6 3h12v18l-2.5-1.6L13 21l-2.5-1.6L8 21l-2-1.3V3Z"
        fill="none"
        stroke="currentColor"
        strokeLinecap="round"
        strokeLinejoin="round"
        strokeWidth="1.8"
      />
      <path
        d="M9 8h6M9 12h6M9 16h3"
        fill="none"
        stroke="currentColor"
        strokeLinecap="round"
        strokeLinejoin="round"
        strokeWidth="1.8"
      />
    </svg>
  );
}

function ToolsIcon() {
  return (
    <svg aria-hidden="true" focusable="false" viewBox="0 0 24 24" width="18" height="18">
      <path
        d="M4 7h9M17 7h3M4 17h3M11 17h9M13 4v6M7 14v6"
        fill="none"
        stroke="currentColor"
        strokeLinecap="round"
        strokeWidth="1.8"
      />
      <circle cx="15" cy="7" r="2" fill="none" stroke="currentColor" strokeWidth="1.8" />
      <circle cx="9" cy="17" r="2" fill="none" stroke="currentColor" strokeWidth="1.8" />
    </svg>
  );
}

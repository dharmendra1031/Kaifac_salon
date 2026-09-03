import { useEffect, useRef, useState, type ReactNode, type RefObject } from 'react';
import logoUrl from '../../assets/logo.png';
import { posToolsTranslations } from '../../core/i18n';
import { usePosLocale } from '../../core/locale';
import type { PosSession, PosWorkspace } from '../../core/types';
import { ChevronIcon, SearchIcon } from '../../shared/components/PosIcons';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';
import type { PosToolTab } from '../../shared/types/posOperations';

export interface PosHeaderProps {
  copy: CheckoutCopy;
  isCompleting: boolean;
  isOnline: boolean;
  isSwitchingBranch: boolean;
  languageControl: ReactNode;
  onBranchChange: (branchId: string) => Promise<void>;
  onLogout: () => void;
  onOpenInvoices: () => void;
  onOpenTools: (tab: PosToolTab) => void;
  onSearchChange: (value: string) => void;
  search: string;
  searchInputRef: RefObject<HTMLInputElement | null>;
  session: PosSession;
  workspace: PosWorkspace;
}

/**
 * POS ke top header ka single owner.
 * Header actions, profile dropdown aur outside-click state yahin rehta hai taaki checkout orchestration me UI-only state mix na ho.
 */
export function PosHeader({
  copy,
  isCompleting,
  isOnline,
  isSwitchingBranch,
  languageControl,
  onBranchChange,
  onLogout,
  onOpenInvoices,
  onOpenTools,
  onSearchChange,
  search,
  searchInputRef,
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
        <small>{copy.checkout}</small>
        <strong>{copy.mainCheckoutWorkspace}</strong>
      </div>
      <div className="modern-pos-brand enterprise-brand">
        <span className="enterprise-brand__mark">
          <img src={logoUrl} alt="SALON" />
        </span>
        <div>
          <strong>SALON</strong>
          <small>Salon POS · {workspace.branch.code}</small>
        </div>
      </div>

      <label className="modern-pos-search">
        <SearchIcon />
        <input
          aria-label={copy.searchPlaceholder}
          onChange={(event) => onSearchChange(event.target.value)}
          placeholder={copy.searchPlaceholder}
          ref={searchInputRef}
          value={search}
        />
        {search && (
          <button aria-label={copy.clear} onClick={() => onSearchChange('')} type="button">
            ×
          </button>
        )}
        <kbd>Ctrl K</kbd>
      </label>

      <div className="pos-header-actions" aria-label={copy.quickActions}>
        <button
          aria-controls="pos-invoice-history-dialog"
          aria-haspopup="dialog"
          onClick={onOpenInvoices}
          title={copy.invoiceHistory}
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
        <span
          className={`figma-pos-sync ${isOnline ? 'is-online' : 'is-offline'}`}
          role="status"
        >
          <i aria-hidden="true" />
          {isOnline ? copy.synced : copy.offline}
        </span>
        <label className="enterprise-branch-control">
          <span>{t('branch')}</span>
          <select
            disabled={branchDisabled}
            onChange={(event) => void onBranchChange(event.target.value)}
            title={`${workspace.branch.code} · ${workspace.branch.name}`}
            value={session.user.currentBranchId}
          >
            {session.user.branches.map((branch) => (
              <option key={branch.branchId} value={branch.branchId}>
                {branch.name}
              </option>
            ))}
          </select>
        </label>
        {languageControl}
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
              <div className="enterprise-profile__mobile-controls">
                <div
                  className={`enterprise-profile__network ${isOnline ? 'is-online' : 'is-offline'}`}
                  role="status"
                >
                  <span aria-hidden="true" />
                  <strong>{isOnline ? copy.online : copy.offline}</strong>
                  <small>{workspace.branch.todayLocalDate}</small>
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
                        {branch.code} · {branch.name}
                      </option>
                    ))}
                  </select>
                </label>
                <div className="enterprise-profile__language">{languageControl}</div>
              </div>
              <button onClick={onLogout} type="button">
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

import type { RefObject } from 'react';
import { usePosLocale } from '../../core/locale';
import type { PosAppointmentSummary, PosCustomerSummary } from '../../core/types';
import { CustomerIcon } from '../../shared/components/PosIcons';
import { AppointmentSelector } from '../appointments/AppointmentSelector';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';
import type { SelectedCustomer } from './customerTypes';
import { CustomerSearch } from './CustomerSearch';

export interface CustomerPanelProps {
  appointmentsEnabled: boolean;
  appointments: PosAppointmentSummary[];
  canManageCustomers: boolean;
  contextNotice: string | null;
  copy: CheckoutCopy;
  customerName: string;
  customerSearch: string;
  customerSearchError: string | null;
  customerSearchResults: PosCustomerSummary[];
  guestMobile: string;
  guestName: string;
  hasCustomerIdentity: boolean;
  isLoadingAppointmentDetails: boolean;
  isLoadingAppointments: boolean;
  isOpen: boolean;
  isSearchingCustomers: boolean;
  onAppointmentChange: (appointmentId: string) => void;
  onClearCustomer: () => void;
  onGuestMobileChange: (value: string) => void;
  onGuestNameChange: (value: string) => void;
  onNewCustomer: () => void;
  onSearchChange: (value: string) => void;
  onSelectCustomer: (customer: PosCustomerSummary) => void;
  onToggle: () => void;
  appointmentSelectRef: RefObject<HTMLSelectElement | null>;
  selectedAppointment: PosAppointmentSummary | undefined;
  selectedAppointmentId: number | null;
  selectedCustomer: SelectedCustomer | null;
  validationAttempted: boolean;
}

export function CustomerPanel(props: CustomerPanelProps) {
  const { t } = usePosLocale();
  const {
    appointments,
    appointmentsEnabled,
    canManageCustomers,
    contextNotice,
    copy,
    customerName,
    customerSearch,
    customerSearchError,
    customerSearchResults,
    guestMobile,
    guestName,
    hasCustomerIdentity,
    isLoadingAppointmentDetails,
    isLoadingAppointments,
    isOpen,
    isSearchingCustomers,
    onAppointmentChange,
    onClearCustomer,
    onGuestMobileChange,
    onGuestNameChange,
    onNewCustomer,
    onSearchChange,
    onSelectCustomer,
    onToggle,
    appointmentSelectRef,
    selectedAppointment,
    selectedAppointmentId,
    selectedCustomer,
    validationAttempted,
  } = props;

  return (
    <>
      <section className="modern-customer-row">
        <span>
          <CustomerIcon />
        </span>
        <div>
          <strong>{customerName}</strong>
          {appointmentsEnabled && (
            <small>
              {selectedAppointment
                ? `${selectedAppointment.localStartTime.slice(0, 5)} · ${selectedAppointment.appointmentNumber}`
                : copy.noAppointment}
            </small>
          )}
        </div>
        <button
          aria-controls="pos-customer-panel"
          aria-expanded={isOpen}
          onClick={onToggle}
          type="button"
        >
          {isOpen ? copy.close : copy.change}
        </button>
      </section>

      {isOpen && (
        <section className="modern-customer-drawer" id="pos-customer-panel">
          <CustomerSearch
            copy={copy}
            error={customerSearchError}
            isLoading={isSearchingCustomers}
            onChange={onSearchChange}
            onSelect={onSelectCustomer}
            results={customerSearchResults}
            value={customerSearch}
          />

          {selectedCustomer && (
            <div className="modern-selected-customer">
              <div>
                <strong>{selectedCustomer.fullName}</strong>
                <small>
                  {selectedCustomer.code} · {selectedCustomer.mobile}
                </small>
              </div>
              <button onClick={onClearCustomer} type="button">
                {copy.useWalkIn}
              </button>
            </div>
          )}
          {canManageCustomers && (
            <button className="modern-secondary-button" onClick={onNewCustomer} type="button">
              <CustomerIcon />
              {copy.newCustomer}
            </button>
          )}

          {appointmentsEnabled && (
            <AppointmentSelector
              appointments={appointments}
              copy={copy}
              disabled={isLoadingAppointments || isLoadingAppointmentDetails}
              inputRef={appointmentSelectRef}
              onChange={onAppointmentChange}
              selectedId={selectedAppointmentId}
            />
          )}

          <details>
            <summary>{copy.guestDetails}</summary>
            <div className="modern-guest-grid">
              <label className={validationAttempted && !hasCustomerIdentity ? 'field-invalid' : ''}>
                <span>{t('guestName')}</span>
                <input
                  disabled={Boolean(selectedCustomer)}
                  onChange={(event) => onGuestNameChange(event.target.value)}
                  value={guestName}
                />
              </label>
              <label>
                <span>
                  {t('guestMobile')} · {t('optional')}
                </span>
                <input
                  disabled={Boolean(selectedCustomer)}
                  inputMode="tel"
                  onChange={(event) => onGuestMobileChange(event.target.value)}
                  value={guestMobile}
                />
              </label>
            </div>
          </details>
          {contextNotice && <small className="modern-context-notice">{contextNotice}</small>}
        </section>
      )}
    </>
  );
}

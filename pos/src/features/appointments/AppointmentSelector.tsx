import type { RefObject } from 'react';
import type { PosAppointmentSummary } from '../../core/types';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';

export interface AppointmentSelectorProps {
  appointments: PosAppointmentSummary[];
  copy: CheckoutCopy;
  disabled: boolean;
  inputRef: RefObject<HTMLSelectElement | null>;
  onChange: (appointmentId: string) => void;
  selectedId: number | null;
}

export function AppointmentSelector({
  appointments,
  copy,
  disabled,
  inputRef,
  onChange,
  selectedId,
}: AppointmentSelectorProps) {
  return (
    <label>
      <span>{copy.appointment}</span>
      <select
        aria-label={copy.appointment}
        disabled={disabled}
        onChange={(event) => onChange(event.target.value)}
        ref={inputRef}
        value={selectedId ?? ''}
      >
        <option value="">{copy.noAppointment}</option>
        {appointments.map((appointment) => (
          <option key={appointment.id} value={appointment.id}>
            {appointment.localStartTime.slice(0, 5)} · {appointment.customerDisplayName} ·{' '}
            {appointment.appointmentNumber}
          </option>
        ))}
      </select>
      <small>{copy.appointmentHelp}</small>
    </label>
  );
}

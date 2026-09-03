import { useMemo, useRef, useState } from 'react';
import type { PosAppointmentSummary } from '../../core/types';

/** Appointment picker ki list/selection/request ownership checkout se alag rakhta hai. */
export function useAppointments() {
  const [appointments, setAppointments] = useState<PosAppointmentSummary[]>([]);
  const [selectedAppointmentId, setSelectedAppointmentId] = useState<number | null>(null);
  const [isLoadingAppointments, setIsLoadingAppointments] = useState(false);
  const [isLoadingAppointmentDetails, setIsLoadingAppointmentDetails] = useState(false);
  const detailsRequestSequenceRef = useRef(0);

  const selectableAppointments = useMemo(
    () => appointments.filter((appointment) => {
      const status = appointment.status.toUpperCase();
      return status === 'CHECKED_IN' || status === 'IN_SERVICE';
    }),
    [appointments],
  );

  function beginDetailsRequest(): number {
    const next = detailsRequestSequenceRef.current + 1;
    detailsRequestSequenceRef.current = next;
    return next;
  }

  function cancelDetailsRequests() {
    detailsRequestSequenceRef.current += 1;
    setIsLoadingAppointmentDetails(false);
  }

  function isDetailsRequestCurrent(requestSequence: number): boolean {
    return requestSequence === detailsRequestSequenceRef.current;
  }

  function resetAppointments() {
    cancelDetailsRequests();
    setAppointments([]);
    setSelectedAppointmentId(null);
    setIsLoadingAppointments(false);
  }

  return {
    appointments,
    beginDetailsRequest,
    cancelDetailsRequests,
    isDetailsRequestCurrent,
    isLoadingAppointmentDetails,
    isLoadingAppointments,
    resetAppointments,
    selectableAppointments,
    selectedAppointmentId,
    setAppointments,
    setIsLoadingAppointmentDetails,
    setIsLoadingAppointments,
    setSelectedAppointmentId,
  };
}

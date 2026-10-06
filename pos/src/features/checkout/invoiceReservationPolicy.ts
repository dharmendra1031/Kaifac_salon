export function restorableInvoiceReservationKey(
  key: string | null | undefined,
  ownerUserId: number | null | undefined,
  currentUserId: number,
  reservationPosNo: number | null | undefined,
  currentPosNo: number,
): string | null {
  return ownerUserId === currentUserId &&
    reservationPosNo === currentPosNo &&
    typeof key === 'string' &&
    key.trim().length > 0 &&
    key.length <= 100
    ? key
    : null;
}

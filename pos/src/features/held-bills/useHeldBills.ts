import { useEffect, useRef, useState } from 'react';
import type { PosSession } from '../../core/types';
import type { PosOperationsCopy } from '../../shared/types/posOperations';
import { errorMessage } from '../../shared/utils/errors';
import { usePosSale } from '../sale/PosSaleProvider';
import {
  createHeldBill,
  discardHeldBill,
  loadHeldBills,
  restoreHeldBill,
  updateHeldBill,
  type HeldBillSummary,
} from './heldBillsApi';

export type HeldBill = HeldBillSummary;

const HELD_BILL_SCHEMA_VERSION = 4;

export function useHeldBills(
  session: PosSession,
  branchId: number,
  copy: PosOperationsCopy,
  active = false,
) {
  const sale = usePosSale();
  const [heldBills, setHeldBills] = useState<HeldBill[]>([]);
  const [holdLabel, setHoldLabel] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const loadSequenceRef = useRef(0);

  const activeHasData = Boolean(
    sale.draft.lines.length ||
      sale.draft.guestMobile.trim() ||
      sale.draft.notes.trim() ||
      sale.draft.discount.valueText.trim(),
  );

  useEffect(() => {
    setHeldBills([]);
    setHoldLabel('');
    setError(null);
    setNotice(null);
    void refreshHeldBills(true);
  }, [branchId, session.accessToken]);

  useEffect(() => {
    if (active) void refreshHeldBills(false);
  }, [active]);

  async function refreshHeldBills(showLoading: boolean) {
    const sequence = ++loadSequenceRef.current;
    if (showLoading) setIsLoading(true);
    try {
      const result = await loadHeldBills(session.accessToken, branchId);
      if (sequence !== loadSequenceRef.current) return;
      setHeldBills(result);
      setError(null);
    } catch (caught: unknown) {
      if (sequence !== loadSequenceRef.current) return;
      setError(errorMessage(caught, 'Unable to load held bills from the server.'));
    } finally {
      if (showLoading && sequence === loadSequenceRef.current) setIsLoading(false);
    }
  }

  async function holdCurrentBill() {
    if (isSaving) return;
    const draft = sale.draft;
    if (!draft || draft.lines.length === 0) {
      setError(copy.noActiveBill);
      return;
    }
    if (!sale.heldBillOrigin && heldBills.length >= 25) {
      setError(copy.holdLimit);
      return;
    }

    const label =
      holdLabel.trim() || draft.guestName.trim() || `${copy.currentBill} ${heldBills.length + 1}`;
    const payload = {
      branchId,
      label,
      schemaVersion: HELD_BILL_SCHEMA_VERSION,
      draft,
      context: sale.captureCheckoutContext(),
    };

    setIsSaving(true);
    setError(null);
    setNotice(null);
    try {
      const result = sale.heldBillOrigin
        ? await updateHeldBill(
            session.accessToken,
            sale.heldBillOrigin.id,
            sale.heldBillOrigin.versionNumber,
            payload,
          )
        : await createHeldBill(session.accessToken, payload);

      setHeldBills((current) => [
        result.summary,
        ...current.filter((item) => item.id !== result.summary.id),
      ]);
      setHoldLabel('');
      sale.reset();
      setNotice(copy.heldSuccess);
    } catch (caught: unknown) {
      setError(errorMessage(caught, 'Unable to save the held bill on the server.'));
      void refreshHeldBills(false);
    } finally {
      setIsSaving(false);
    }
  }

  async function restoreHeldBillToCheckout(bill: HeldBill): Promise<boolean> {
    if (isSaving) return false;
    if (activeHasData && !window.confirm(copy.replaceBill)) return false;

    setIsSaving(true);
    setError(null);
    setNotice(null);
    try {
      const result = await restoreHeldBill(session.accessToken, bill.id);
      if (result.summary.branchId !== branchId || result.draft.branchId !== branchId) {
        throw new Error('The held bill belongs to a different POS branch.');
      }

      sale.replaceDraft(result.draft);
      if (result.context) sale.restoreCheckoutContext(result.context);
      else sale.resetCheckoutContext();
      sale.setHeldBillOrigin({
        id: result.summary.id,
        versionNumber: result.summary.versionNumber,
      });
      setHoldLabel(result.summary.label);
      setHeldBills((current) =>
        current.map((item) => (item.id === result.summary.id ? result.summary : item)),
      );
      setNotice(copy.heldSuccess);
      return true;
    } catch (caught: unknown) {
      setError(errorMessage(caught, 'Unable to restore the held bill from the server.'));
      void refreshHeldBills(false);
      return false;
    } finally {
      setIsSaving(false);
    }
  }

  async function deleteHeldBill(bill: HeldBill) {
    if (isSaving || !window.confirm(copy.deleteBill)) return;

    setIsSaving(true);
    setError(null);
    setNotice(null);
    try {
      await discardHeldBill(session.accessToken, bill.id, bill.versionNumber);
      setHeldBills((current) => current.filter((item) => item.id !== bill.id));
      if (sale.heldBillOrigin?.id === bill.id) sale.clearHeldBillOrigin();
    } catch (caught: unknown) {
      setError(errorMessage(caught, 'Unable to discard the held bill on the server.'));
      void refreshHeldBills(false);
    } finally {
      setIsSaving(false);
    }
  }

  return {
    activeDraft: sale.draft,
    deleteHeldBill,
    error,
    heldBills,
    holdCurrentBill,
    holdLabel,
    isLoading,
    isSaving,
    notice,
    restoreHeldBill: restoreHeldBillToCheckout,
    setHoldLabel,
  };
}

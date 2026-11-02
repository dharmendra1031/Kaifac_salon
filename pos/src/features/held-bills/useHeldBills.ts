import { useEffect, useRef, useState } from 'react';
import { checkoutTranslations } from '../../core/i18n';
import type { PosSession } from '../../core/types';
import { ApiError } from '../../shared/api/apiClient';
import type { PosOperationsCopy } from '../../shared/types/posOperations';
import { errorMessage } from '../../shared/utils/errors';
import { createKey } from '../../shared/utils/keys';
import { hasCheckoutDraftData } from '../checkout/checkoutDerivedState';
import { usePosSale } from '../sale/PosSaleProvider';
import { deleteTempInvoice } from '../sale/tempInvoiceApi';
import {
  createHeldBill,
  discardHeldBill,
  discardActiveBranchHeldBills,
  loadHeldBills,
  restoreHeldBill,
  updateHeldBill,
  type HeldBillPayload,
  type HeldBillSummary,
} from './heldBillsApi';
import {
  legacyHeldBillIdempotencyKey,
  readInvalidLegacyHeldBills,
  readLegacyHeldBills,
  removeLegacyHeldBill,
  type InvalidLegacyHeldBill,
} from './legacyHeldBills';
import { resetActiveBranchStorage } from './resetActiveBranchStorage';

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
  const [invalidLegacyBills, setInvalidLegacyBills] = useState<InvalidLegacyHeldBill[]>([]);
  const [holdLabel, setHoldLabel] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const loadSequenceRef = useRef(0);
  const initializedRef = useRef(false);
  const createIdempotencyKeyRef = useRef<string | null>(null);

  function activeHasData() {
    const context = sale.captureCheckoutContext();
    return hasCheckoutDraftData(sale.draft, {
      appointmentId: context?.appointmentId ?? null,
      hasSelectedCustomer: Boolean(context?.customer),
      isDefaultWalkIn: Object.values(checkoutTranslations).some(
        (translation) => sale.draft.guestName.trim() === translation.walkInCustomer,
      ),
      lineDiscounts: context?.lineDiscounts ?? {},
      lineEmployeeIds: context?.lineEmployeeIds ?? {},
      lineOverrides: context?.lineOverrides ?? {},
    });
  }

  useEffect(() => {
    initializedRef.current = false;
    setHeldBills([]);
    setInvalidLegacyBills([]);
    setHoldLabel('');
    setError(null);
    setNotice(null);
    createIdempotencyKeyRef.current = null;
    void initializeHeldBills();
  }, [branchId, session.accessToken, session.user.salonId]);

  useEffect(() => {
    if (active && initializedRef.current) void refreshHeldBills(false);
  }, [active]);

  useEffect(() => {
    if (!sale.heldBillOrigin && sale.draft.lines.length === 0) setHoldLabel('');
  }, [sale.heldBillOrigin?.id, sale.draft.lines.length]);

  async function initializeHeldBills() {
    const sequence = ++loadSequenceRef.current;
    setIsLoading(true);
    let migrationError: string | null = null;

    try {
      migrationError = await migrateLegacyHeldBills();
      const result = await loadHeldBills(session.accessToken, branchId);
      if (sequence !== loadSequenceRef.current) return;
      setHeldBills(result);
      setInvalidLegacyBills(readInvalidLegacyHeldBills(session.user.salonId, branchId));
      setError(migrationError);
    } catch (caught: unknown) {
      if (sequence !== loadSequenceRef.current) return;
      setError(errorMessage(caught, 'Unable to load held bills from the server.'));
    } finally {
      if (sequence === loadSequenceRef.current) {
        initializedRef.current = true;
        setIsLoading(false);
      }
    }
  }

  async function migrateLegacyHeldBills(): Promise<string | null> {
    const legacyBills = readLegacyHeldBills(session.user.salonId, branchId);
    if (legacyBills.length === 0) return null;

    const failures: string[] = [];
    for (const legacyBill of legacyBills) {
      const payload: HeldBillPayload = {
        branchId,
        label: legacyBill.label,
        schemaVersion: HELD_BILL_SCHEMA_VERSION,
        draft: legacyBill.draft,
        context: legacyBill.context,
      };
      try {
        await createHeldBill(
          session.accessToken,
          payload,
          legacyHeldBillIdempotencyKey(session.user.salonId, branchId, legacyBill.id),
        );
        removeLegacyHeldBill(session.user.salonId, branchId, legacyBill.id);
      } catch (caught: unknown) {
        failures.push(`${legacyBill.label}: ${errorMessage(caught, 'Could not move this older bill to the server.')}`);
      }
    }

    return failures.length > 0 ? failures.join(' ') : null;
  }

  async function refreshHeldBills(showLoading: boolean, preserveError = false) {
    const sequence = ++loadSequenceRef.current;
    if (showLoading) setIsLoading(true);
    try {
      const result = await loadHeldBills(session.accessToken, branchId);
      if (sequence !== loadSequenceRef.current) return;
      setHeldBills(result);
      if (!preserveError) setError(null);
    } catch (caught: unknown) {
      if (sequence !== loadSequenceRef.current) return;
      setError(errorMessage(caught, 'Unable to load held bills from the server.'));
    } finally {
      if (showLoading && sequence === loadSequenceRef.current) setIsLoading(false);
    }
  }

  async function holdCurrentBill() {
    if (isSaving) return false;
    const draft = sale.draft;
    if (!draft || draft.lines.length === 0) {
      setError(copy.noActiveBill);
      return false;
    }
    if (!sale.heldBillOrigin && heldBills.length >= 25) {
      setError(copy.holdLimit);
      return false;
    }

    const label =
      holdLabel.trim() || draft.guestName.trim() || `${copy.currentBill} ${heldBills.length + 1}`;
    const payload: HeldBillPayload = {
      branchId,
      label,
      schemaVersion: HELD_BILL_SCHEMA_VERSION,
      draft,
      context: sale.captureCheckoutContext(),
    };

    // Any GET started before this mutation is stale as soon as the write begins.
    loadSequenceRef.current += 1;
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
        : await createNewHeldBill(payload);

      setHeldBills((current) => [
        result.summary,
        ...current.filter((item) => item.id !== result.summary.id),
      ]);
      createIdempotencyKeyRef.current = null;
      setHoldLabel('');
      sale.reset();
      setNotice(copy.heldSuccess);
      return true;
    } catch (caught: unknown) {
      if (!isUncertainWriteError(caught)) createIdempotencyKeyRef.current = null;
      setError(errorMessage(caught, 'Unable to save the held bill on the server.'));
      void refreshHeldBills(false, true);
      return false;
    } finally {
      setIsSaving(false);
    }
  }

  function createNewHeldBill(payload: HeldBillPayload) {
    const key = createIdempotencyKeyRef.current ?? createKey('held-create');
    createIdempotencyKeyRef.current = key;
    return createHeldBill(session.accessToken, payload, key);
  }

  async function restoreHeldBillToCheckout(bill: HeldBill): Promise<boolean> {
    if (isSaving) return false;
    if (activeHasData() && !window.confirm(copy.replaceBill)) return false;

    loadSequenceRef.current += 1;
    setIsSaving(true);
    setError(null);
    setNotice(null);
    try {
      const result = await restoreHeldBill(session.accessToken, bill.id);
      if (
        result.schemaVersion !== HELD_BILL_SCHEMA_VERSION ||
        result.summary.branchId !== branchId ||
        result.draft.branchId !== branchId
      ) {
        throw new Error('The held bill is not compatible with this POS checkout.');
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
      void refreshHeldBills(false, true);
      return false;
    } finally {
      setIsSaving(false);
    }
  }

  async function deleteHeldBill(bill: HeldBill) {
    if (isSaving || !window.confirm(copy.deleteBill)) return;

    loadSequenceRef.current += 1;
    setIsSaving(true);
    setError(null);
    setNotice(null);
    try {
      await discardHeldBill(session.accessToken, bill.id, bill.versionNumber);
      setHeldBills((current) => current.filter((item) => item.id !== bill.id));
      if (sale.heldBillOrigin?.id === bill.id) {
        sale.clearHeldBillOrigin();
        setHoldLabel('');
      }
    } catch (caught: unknown) {
      setError(errorMessage(caught, 'Unable to discard the held bill on the server.'));
      void refreshHeldBills(false, true);
    } finally {
      setIsSaving(false);
    }
  }

  function discardInvalidLegacyBill(bill: InvalidLegacyHeldBill) {
    if (!window.confirm(`Discard the unrecoverable older bill "${bill.label}" from this browser?`))
      return;
    if (!removeLegacyHeldBill(session.user.salonId, branchId, bill.id)) {
      setError(
        'The older bill could not be removed from this browser. Check browser storage and retry.',
      );
      return;
    }
    setInvalidLegacyBills(readInvalidLegacyHeldBills(session.user.salonId, branchId));
    setError(null);
  }

  async function resetActiveBranch() {
    if (isSaving || isLoading) return;
    if (!window.confirm('Delete all held bills and the current checkout for this active branch, clear its POS browser data, then refresh? This cannot be undone.')) return;
    const posNo = session.user.branches.find((branch) => branch.branchId === branchId)?.posNo ?? 1;
    setIsSaving(true);
    setError(null);
    try {
      await discardActiveBranchHeldBills(session.accessToken, branchId);
      await sale.persistNow();
      await deleteTempInvoice(session.accessToken, branchId, posNo);
      resetActiveBranchStorage(session.user.salonId, session.user.userId, branchId, posNo);
      window.location.reload();
    } catch (caught: unknown) {
      setError(errorMessage(caught, 'Could not finish resetting this branch. Refresh and retry.'));
      void refreshHeldBills(false, true);
    } finally {
      setIsSaving(false);
    }
  }

  return {
    activeDraft: sale.draft,
    deleteHeldBill,
    discardInvalidLegacyBill,
    error,
    heldBills,
    invalidLegacyBills,
    holdCurrentBill,
    holdLabel,
    isLoading,
    isSaving,
    notice,
    restoreHeldBill: restoreHeldBillToCheckout,
    refreshHeldBills,
    resetActiveBranch,
    canResetActiveBranch: session.user.permissions.includes('pos.void') && session.user.permissions.includes('pos.create_sale'),
    setHoldLabel,
  };
}

function isUncertainWriteError(error: unknown): boolean {
  return (
    error instanceof ApiError && (error.status === 0 || error.status === 408 || error.status >= 500)
  );
}

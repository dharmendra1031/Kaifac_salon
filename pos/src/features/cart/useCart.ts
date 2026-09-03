import { useEffect, useState } from 'react';
import type { PosSaleDraft } from '../../core/types';
import type { LineDiscountDraft, LineOverrideDraft } from './cartTypes';
import { omitKey, pruneRecord, updateNumberRecord } from '../../shared/utils/records';

export function useCart(
  lines: PosSaleDraft['lines'],
  removeItem: (itemId: number) => void,
) {
  const [lineEmployeeIds, setLineEmployeeIds] = useState<Record<string, number>>({});
  const [lineDiscounts, setLineDiscounts] = useState<Record<string, LineDiscountDraft>>({});
  const [lineOverrides, setLineOverrides] = useState<Record<string, LineOverrideDraft>>({});
  const [activeLineId, setActiveLineId] = useState<number | null>(null);

  useEffect(() => {
    const ids = new Set(lines.map((line) => line.id));
    setLineEmployeeIds((current) => pruneRecord(current, ids));
    setLineDiscounts((current) => pruneRecord(current, ids));
    setLineOverrides((current) => pruneRecord(current, ids));
    if (activeLineId && !ids.has(activeLineId)) setActiveLineId(null);
  }, [lines, activeLineId]);

  function setLineEmployee(lineId: number, employeeId: number | null) {
    setLineEmployeeIds((current) => updateNumberRecord(current, lineId, employeeId));
  }

  function setLineDiscount(lineId: number, value: LineDiscountDraft) {
    setLineDiscounts((current) => ({ ...current, [lineId]: value }));
  }

  function setLineOverride(lineId: number, value: LineOverrideDraft) {
    setLineOverrides((current) => ({ ...current, [lineId]: value }));
  }

  function clearLineOptions(lineId: number) {
    setLineDiscounts((current) => omitKey(current, lineId));
    setLineOverrides((current) => omitKey(current, lineId));
  }

  function removeCartLine(lineId: number) {
    removeItem(lineId);
    setLineEmployeeIds((current) => omitKey(current, lineId));
    clearLineOptions(lineId);
    if (activeLineId === lineId) setActiveLineId(null);
  }

  function resetCartContext() {
    setLineEmployeeIds({});
    setLineDiscounts({});
    setLineOverrides({});
    setActiveLineId(null);
  }

  return {
    activeLineId,
    clearLineOptions,
    lineDiscounts,
    lineEmployeeIds,
    lineOverrides,
    removeCartLine,
    resetCartContext,
    setActiveLineId,
    setLineDiscount,
    setLineDiscounts,
    setLineEmployee,
    setLineEmployeeIds,
    setLineOverride,
    setLineOverrides,
  };
}

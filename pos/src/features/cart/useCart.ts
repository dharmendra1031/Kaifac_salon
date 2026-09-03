import { useEffect, useState } from 'react';
import type { PosSaleDraft } from '../../core/types';
import {
  posItemKey,
  type PosItemIdentity,
} from '../../shared/utils/itemTypes';
import { omitKey, pruneRecord, updateNumberRecord } from '../../shared/utils/records';
import type { LineDiscountDraft, LineOverrideDraft } from './cartTypes';

export function useCart(
  lines: PosSaleDraft['lines'],
  removeItem: (item: PosItemIdentity) => void,
) {
  const [lineEmployeeIds, setLineEmployeeIds] = useState<Record<string, number>>({});
  const [lineDiscounts, setLineDiscounts] = useState<Record<string, LineDiscountDraft>>({});
  const [lineOverrides, setLineOverrides] = useState<Record<string, LineOverrideDraft>>({});
  const [activeLineKey, setActiveLineKey] = useState<string | null>(null);

  useEffect(() => {
    const keys = new Set(lines.map(posItemKey));
    setLineEmployeeIds((current) => pruneRecord(current, keys));
    setLineDiscounts((current) => pruneRecord(current, keys));
    setLineOverrides((current) => pruneRecord(current, keys));
    if (activeLineKey && !keys.has(activeLineKey)) setActiveLineKey(null);
  }, [lines, activeLineKey]);

  function setLineEmployee(lineKey: string, employeeId: number | null) {
    setLineEmployeeIds((current) => updateNumberRecord(current, lineKey, employeeId));
  }

  function setLineDiscount(lineKey: string, value: LineDiscountDraft) {
    setLineDiscounts((current) => ({ ...current, [lineKey]: value }));
  }

  function setLineOverride(lineKey: string, value: LineOverrideDraft) {
    setLineOverrides((current) => ({ ...current, [lineKey]: value }));
  }

  function clearLineOptions(lineKey: string) {
    setLineDiscounts((current) => omitKey(current, lineKey));
    setLineOverrides((current) => omitKey(current, lineKey));
  }

  function removeCartLine(item: PosItemIdentity) {
    const lineKey = posItemKey(item);
    removeItem(item);
    setLineEmployeeIds((current) => omitKey(current, lineKey));
    clearLineOptions(lineKey);
    if (activeLineKey === lineKey) setActiveLineKey(null);
  }

  function resetCartContext() {
    setLineEmployeeIds({});
    setLineDiscounts({});
    setLineOverrides({});
    setActiveLineKey(null);
  }

  return {
    activeLineKey,
    clearLineOptions,
    lineDiscounts,
    lineEmployeeIds,
    lineOverrides,
    removeCartLine,
    resetCartContext,
    setActiveLineKey,
    setLineDiscount,
    setLineDiscounts,
    setLineEmployee,
    setLineEmployeeIds,
    setLineOverride,
    setLineOverrides,
  };
}

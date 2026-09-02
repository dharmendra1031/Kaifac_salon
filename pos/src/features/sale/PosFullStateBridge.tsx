import { useEffect } from 'react';
import type { PosSession } from '../../core/types';
import { readStoredPosDraft } from './PosSaleProvider';

type HeldBillRecord = { id: string; createdAtUtc?: string };
type LineUiSnapshot = {
  signature: string;
  employeeId: string;
  discountMethod: string;
  discountValue: string;
  discountReason: string;
  overridePrice: string;
  overrideReason: string;
};
type PaymentUiSnapshot = { methodId: string; amount: string; tenderOrReference: string };
export type HeldSaleContext = {
  customerCode: string;
  customerName: string;
  appointmentId: string;
  lines: LineUiSnapshot[];
  payments: PaymentUiSnapshot[];
};
type PendingHold = { capturedAtUtc: string; snapshot: HeldSaleContext };
type PendingRestore = { billId: string; snapshot: HeldSaleContext };

const heldBillsPrefix = 'SALON:pos:held-bills:';
const heldUiPrefix = 'SALON:pos:held-ui:';
const pendingHoldPrefix = 'SALON:pos:pending-hold-ui:';
const pendingRestorePrefix = 'SALON:pos:pending-restore-ui:';

export function PosFullStateBridge({ session }: { session: PosSession }) {
  const branchId = session.user.currentBranchId || session.user.defaultBranchId;
  const scopeKey = `${session.user.salonId}:${branchId}`;

  useEffect(() => {
    const heldBillsKey = `${heldBillsPrefix}${scopeKey}`;
    const heldUiKey = `${heldUiPrefix}${scopeKey}`;
    const pendingHoldKey = `${pendingHoldPrefix}${scopeKey}`;
    const pendingRestoreKey = `${pendingRestorePrefix}${scopeKey}`;

    reconcilePendingHold(heldBillsKey, heldUiKey, pendingHoldKey);
    const pendingRestore = readJson<PendingRestore>(pendingRestoreKey);
    if (pendingRestore?.snapshot) {
      removeStorage(pendingRestoreKey);
      void restoreSnapshot(pendingRestore.snapshot, branchId);
    }

    function handleClickCapture(event: MouseEvent) {
      const target = event.target instanceof Element ? event.target : null;
      const button = target?.closest<HTMLButtonElement>('button');
      if (!button) return;

      if (button.matches('.hold-current-card .button-primary')) {
        writeJson<PendingHold>(pendingHoldKey, {
          capturedAtUtc: new Date().toISOString(),
          snapshot: captureHeldSaleContext(branchId),
        });
        return;
      }

      const card = button.closest<HTMLElement>('.held-bill-card');
      if (!card) return;
      const buttons = Array.from(card.querySelectorAll<HTMLButtonElement>('button'));
      const buttonIndex = buttons.indexOf(button);
      const billId = heldBillIdForCard(card, heldBillsKey);
      if (!billId) return;

      if (buttonIndex === 0) {
        const snapshot = readSnapshotMap(heldUiKey)[billId];
        if (!snapshot) return;
        writeJson<PendingRestore>(pendingRestoreKey, { billId, snapshot });
        window.setTimeout(() => {
          const stillHeld = readHeldBills(heldBillsKey).some((item) => item.id === billId);
          if (stillHeld) removeStorage(pendingRestoreKey);
        }, 0);
      } else if (buttonIndex === 1) {
        window.setTimeout(() => {
          const stillHeld = readHeldBills(heldBillsKey).some((item) => item.id === billId);
          if (!stillHeld) removeSnapshot(heldUiKey, billId);
        }, 0);
      }
    }

    document.addEventListener('click', handleClickCapture, true);
    return () => document.removeEventListener('click', handleClickCapture, true);
  }, [branchId, scopeKey]);

  return null;
}

export function captureHeldSaleContext(branchId: number): HeldSaleContext {
  const customerCard = queryOne<HTMLElement>('.modern-selected-customer', '.selected-customer-card');
  const customerMeta = customerCard?.querySelector<HTMLElement>('small, span')?.textContent ?? '';
  const customerCode = customerMeta.split('·')[0]?.trim() ?? '';
  const customerName = customerCard?.querySelector<HTMLElement>('strong')?.textContent?.trim() ?? '';
  const appointmentId = appointmentSelect()?.value ?? '';
  const draftLines = readStoredPosDraft(branchId)?.lines ?? [];

  const lines = lineRows().map((row, index) => {
    const adjustment = queryWithin<HTMLElement>(row, '.modern-line-options', '.line-adjustments');
    const inputs = adjustment ? Array.from(adjustment.querySelectorAll<HTMLInputElement>('input')) : [];
    const draftLine = draftLines[index];
    return {
      signature: draftLine
        ? itemSignature(draftLine.type, draftLine.id)
        : legacyLineSignature(row),
      employeeId: employeeSelect(row)?.value ?? '',
      discountMethod: adjustment?.querySelector<HTMLSelectElement>('fieldset:first-of-type select')?.value ?? 'AMOUNT',
      discountValue: inputs[0]?.value ?? '',
      discountReason: inputs[1]?.value ?? '',
      overridePrice: inputs[2]?.value ?? '',
      overrideReason: inputs[3]?.value ?? '',
    };
  });

  const payments = paymentRows().map((row) => {
    const inputs = Array.from(row.querySelectorAll<HTMLInputElement>('input'));
    return {
      methodId: row.querySelector<HTMLSelectElement>('select')?.value ?? '',
      amount: inputs[0]?.value ?? '',
      tenderOrReference: inputs[1]?.value ?? '',
    };
  });

  return { customerCode, customerName, appointmentId, lines, payments };
}

export function queueHeldSaleContextRestore(
  session: PosSession,
  billId: string,
  snapshot: HeldSaleContext,
): boolean {
  const branchId = session.user.currentBranchId || session.user.defaultBranchId;
  const scopeKey = `${session.user.salonId}:${branchId}`;
  return writeJson<PendingRestore>(`${pendingRestorePrefix}${scopeKey}`, { billId, snapshot });
}

function reconcilePendingHold(heldBillsKey: string, heldUiKey: string, pendingHoldKey: string) {
  const pending = readJson<PendingHold>(pendingHoldKey);
  if (!pending?.snapshot) return;
  const capturedAt = Date.parse(pending.capturedAtUtc);
  if (!Number.isFinite(capturedAt) || Date.now() - capturedAt > 120_000) {
    removeStorage(pendingHoldKey);
    return;
  }
  const newest = readHeldBills(heldBillsKey)[0];
  if (!newest?.id) return;
  const snapshots = readSnapshotMap(heldUiKey);
  snapshots[newest.id] = pending.snapshot;
  writeJson(heldUiKey, snapshots);
  removeStorage(pendingHoldKey);
}

async function restoreSnapshot(snapshot: HeldSaleContext, branchId: number) {
  try {
    await waitFor(() => queryOne('.modern-pos-shell', '.phase-three-pos'));

    if (snapshot.customerCode || snapshot.customerName) {
      await restoreCustomer(snapshot.customerCode || snapshot.customerName);
    }

    if (snapshot.appointmentId) {
      await openCustomerPanel();
      const appointment = await waitFor(() => {
        const select = appointmentSelect();
        return select && Array.from(select.options).some((option) => option.value === snapshot.appointmentId) ? select : null;
      });
      setControlValue(appointment, snapshot.appointmentId);
      appointment.dispatchEvent(new Event('change', { bubbles: true }));
      await waitFor(() => !appointment.disabled && appointment.value === snapshot.appointmentId);
    }

    await restoreLines(snapshot.lines, branchId);

    if (snapshot.payments.length > 0) {
      const pay = await waitFor(() => queryOne<HTMLButtonElement>('.modern-cart-summary > button:not(:disabled)', '.cart-calculate:not(:disabled)'));
      pay.click();
      await restorePayments(snapshot.payments);
    }
  } catch (error) {
    console.warn('POS held bill UI state could not be fully restored.', error);
  }
}

async function openCustomerPanel() {
  if (document.querySelector('.modern-customer-drawer') || document.querySelector('.sale-context-panel')) return;
  const change = await waitFor(() => document.querySelector<HTMLButtonElement>('.modern-customer-row > button'));
  change.click();
  await waitFor(() => document.querySelector('.modern-customer-drawer'));
}

async function restoreCustomer(searchValue: string) {
  const selected = queryOne<HTMLElement>('.modern-selected-customer', '.selected-customer-card');
  if (selected?.textContent?.includes(searchValue)) return;

  await openCustomerPanel();
  const input = await waitFor(() => queryOne<HTMLInputElement>('.modern-customer-search input', '.customer-search-field input:not(:disabled)'));
  setControlValue(input, searchValue);
  input.dispatchEvent(new Event('input', { bubbles: true }));
  input.dispatchEvent(new Event('change', { bubbles: true }));

  const result = await waitFor(() => Array.from(document.querySelectorAll<HTMLButtonElement>('.modern-customer-results button, .customer-results button'))
    .find((button) => button.textContent?.includes(searchValue)) ?? null);
  result.click();
  await waitFor(() => queryOne('.modern-selected-customer', '.selected-customer-card'));
}

async function restoreLines(lines: LineUiSnapshot[], branchId: number) {
  if (lines.length === 0) return;
  await waitFor(() => lineRows().length > 0 ? lineRows() : null);

  const rows = lineRows();
  const draftLines = readStoredPosDraft(branchId)?.lines ?? [];
  const stableRows = new Map<string, HTMLElement[]>();
  const legacyRows = new Map<string, HTMLElement[]>();
  const usedRows = new Set<HTMLElement>();

  rows.forEach((row, index) => {
    const draftLine = draftLines[index];
    if (draftLine) {
      addMappedRow(stableRows, itemSignature(draftLine.type, draftLine.id), row);
    }
    addMappedRow(legacyRows, legacyLineSignature(row), row);
  });

  for (const saved of lines) {
    const row = takeMappedRow(stableRows, saved.signature, usedRows)
      ?? takeMappedRow(legacyRows, saved.signature, usedRows);
    if (!row) continue;
    usedRows.add(row);

    const employee = employeeSelect(row);
    if (employee && saved.employeeId && Array.from(employee.options).some((option) => option.value === saved.employeeId)) {
      setControlValue(employee, saved.employeeId);
      employee.dispatchEvent(new Event('change', { bubbles: true }));
      await pause();
    }

    const adjustment = queryWithin<HTMLElement>(row, '.modern-line-options', '.line-adjustments');
    if (!adjustment) continue;
    const method = adjustment.querySelector<HTMLSelectElement>('fieldset:first-of-type select');
    if (method) {
      setControlValue(method, saved.discountMethod || 'AMOUNT');
      method.dispatchEvent(new Event('change', { bubbles: true }));
      await pause();
    }

    const inputs = Array.from(adjustment.querySelectorAll<HTMLInputElement>('input'));
    setInput(inputs[0], saved.discountValue);
    setInput(inputs[1], saved.discountReason);
    setInput(inputs[2], saved.overridePrice);
    setInput(inputs[3], saved.overrideReason);
    await pause();
  }
}

async function restorePayments(payments: PaymentUiSnapshot[]) {
  await waitFor(() => queryOne('.modern-payment-list', '.split-payment-panel'));

  if (payments.length > 1 && document.querySelector('.modern-payment-list')) {
    const split = document.querySelector<HTMLButtonElement>('.modern-split-toggle');
    if (split) {
      split.click();
      await pause();
    }
  }

  while (paymentRows().length < payments.length) {
    const add = queryOne<HTMLButtonElement>('.modern-add-payment:not(:disabled)', '.split-payment-heading .button-secondary:not(:disabled)');
    if (!add) break;
    add.click();
    await pause();
  }

  for (let index = 0; index < payments.length; index++) {
    const saved = payments[index];
    let row = paymentRows()[index];
    if (!row) continue;

    const method = row.querySelector<HTMLSelectElement>('select');
    if (method && saved.methodId && Array.from(method.options).some((option) => option.value === saved.methodId)) {
      setControlValue(method, saved.methodId);
      method.dispatchEvent(new Event('change', { bubbles: true }));
      await pause();
    }

    row = paymentRows()[index];
    const inputs = row ? Array.from(row.querySelectorAll<HTMLInputElement>('input')) : [];
    setInput(inputs[0], saved.amount);
    setInput(inputs[1], saved.tenderOrReference);
    await pause();
  }
}

function appointmentSelect(): HTMLSelectElement | null {
  return queryOne<HTMLSelectElement>('.modern-customer-drawer > label select', '.sale-context-panel select');
}

function lineRows(): HTMLElement[] {
  return Array.from(document.querySelectorAll<HTMLElement>('.modern-cart-line, .phase-three-line'));
}

function paymentRows(): HTMLElement[] {
  return Array.from(document.querySelectorAll<HTMLElement>('.modern-payment-list article, .split-payment-row'));
}

function employeeSelect(row: HTMLElement): HTMLSelectElement | null {
  return queryWithin<HTMLSelectElement>(row, '.modern-line-options__content > label select', '.line-employee-field select');
}

function itemSignature(type: string, id: string | number): string {
  return normalizeSignature(`${type}:${id}`);
}

function legacyLineSignature(row: HTMLElement): string {
  return normalizeSignature(
    queryWithin<HTMLElement>(row, '.modern-cart-line__main strong', '.line-main strong')
      ?.textContent
      ?.trim() ?? '',
  );
}

function normalizeSignature(value: string): string {
  return value.trim().replace(/\s+/g, ' ').toLocaleLowerCase();
}

function addMappedRow(map: Map<string, HTMLElement[]>, signature: string, row: HTMLElement) {
  const normalized = normalizeSignature(signature);
  if (!normalized) return;
  const values = map.get(normalized) ?? [];
  values.push(row);
  map.set(normalized, values);
}

function takeMappedRow(
  map: Map<string, HTMLElement[]>,
  signature: string,
  usedRows: Set<HTMLElement>,
): HTMLElement | null {
  const candidates = map.get(normalizeSignature(signature));
  if (!candidates) return null;
  while (candidates.length > 0) {
    const row = candidates.shift();
    if (row && !usedRows.has(row)) return row;
  }
  return null;
}

function queryOne<T extends Element = Element>(...selectors: string[]): T | null {
  for (const selector of selectors) {
    const element = document.querySelector<T>(selector);
    if (element) return element;
  }
  return null;
}

function queryWithin<T extends Element = Element>(scope: ParentNode, ...selectors: string[]): T | null {
  for (const selector of selectors) {
    const element = scope.querySelector<T>(selector);
    if (element) return element;
  }
  return null;
}

function setInput(input: HTMLInputElement | undefined, value: string) {
  if (!input) return;
  setControlValue(input, value);
  input.dispatchEvent(new Event('input', { bubbles: true }));
  input.dispatchEvent(new Event('change', { bubbles: true }));
}

function setControlValue(element: HTMLInputElement | HTMLSelectElement, value: string) {
  const prototype = element instanceof HTMLSelectElement ? HTMLSelectElement.prototype : HTMLInputElement.prototype;
  const setter = Object.getOwnPropertyDescriptor(prototype, 'value')?.set;
  if (setter) setter.call(element, value);
  else element.value = value;
}

async function waitFor<T>(resolver: () => T | null | undefined, timeoutMilliseconds = 12_000): Promise<T> {
  const started = Date.now();
  while (Date.now() - started < timeoutMilliseconds) {
    const value = resolver();
    if (value) return value;
    await new Promise((resolve) => window.setTimeout(resolve, 100));
  }
  throw new Error('Timed out while restoring POS held bill state.');
}

function pause(): Promise<void> {
  return new Promise((resolve) => window.setTimeout(resolve, 0));
}

function heldBillIdForCard(card: HTMLElement, storageKey: string): string | null {
  const cards = Array.from(document.querySelectorAll<HTMLElement>('.held-bill-card'));
  const index = cards.indexOf(card);
  return index >= 0 ? readHeldBills(storageKey)[index]?.id ?? null : null;
}

function readHeldBills(storageKey: string): HeldBillRecord[] {
  const value = readJson<unknown>(storageKey);
  if (!Array.isArray(value)) return [];
  return value.flatMap((item) => {
    if (!item || typeof item !== 'object') return [];
    const bill = item as Partial<HeldBillRecord>;
    return typeof bill.id === 'string' && bill.id ? [{ id: bill.id, createdAtUtc: bill.createdAtUtc }] : [];
  });
}

function readSnapshotMap(storageKey: string): Record<string, HeldSaleContext> {
  const value = readJson<unknown>(storageKey);
  return value && typeof value === 'object' && !Array.isArray(value) ? value as Record<string, HeldSaleContext> : {};
}

function removeSnapshot(storageKey: string, billId: string) {
  const snapshots = readSnapshotMap(storageKey);
  delete snapshots[billId];
  writeJson(storageKey, snapshots);
}

function readJson<T>(storageKey: string): T | null {
  try {
    const raw = window.localStorage.getItem(storageKey);
    return raw ? JSON.parse(raw) as T : null;
  } catch {
    return null;
  }
}

function writeJson<T>(storageKey: string, value: T): boolean {
  try {
    window.localStorage.setItem(storageKey, JSON.stringify(value));
    return true;
  } catch {
    // Main POS flow already handles local storage failure visibly.
    return false;
  }
}

function removeStorage(storageKey: string) {
  try {
    window.localStorage.removeItem(storageKey);
  } catch {
    // Ignore cleanup failure.
  }
}

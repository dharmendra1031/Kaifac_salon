import { useEffect } from 'react';
import type { PosSession } from '../../core/types';

type HeldBillRecord = {
  id: string;
  createdAtUtc?: string;
};

type LineUiSnapshot = {
  signature: string;
  employeeId: string;
  discountMethod: string;
  discountValue: string;
  discountReason: string;
  overridePrice: string;
  overrideReason: string;
};

type PaymentUiSnapshot = {
  methodId: string;
  amount: string;
  tenderOrReference: string;
};

type PosUiSnapshot = {
  customerCode: string;
  customerName: string;
  appointmentId: string;
  lines: LineUiSnapshot[];
  payments: PaymentUiSnapshot[];
};

type PendingHold = {
  capturedAtUtc: string;
  snapshot: PosUiSnapshot;
};

type PendingRestore = {
  billId: string;
  snapshot: PosUiSnapshot;
};

const heldBillsPrefix = 'kaifac:pos:held-bills:';
const heldUiPrefix = 'kaifac:pos:held-ui:';
const pendingHoldPrefix = 'kaifac:pos:pending-hold-ui:';
const pendingRestorePrefix = 'kaifac:pos:pending-restore-ui:';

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
      void restoreSnapshot(pendingRestore.snapshot);
    }

    function handleClickCapture(event: MouseEvent) {
      const target = event.target instanceof Element ? event.target : null;
      const button = target?.closest<HTMLButtonElement>('button');
      if (!button) return;

      if (button.matches('.hold-current-card .button-primary')) {
        writeJson<PendingHold>(pendingHoldKey, {
          capturedAtUtc: new Date().toISOString(),
          snapshot: captureSnapshot(),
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
  }, [scopeKey]);

  return null;
}

function captureSnapshot(): PosUiSnapshot {
  const customerCard = document.querySelector<HTMLElement>('.selected-customer-card');
  const customerMeta = customerCard?.querySelector<HTMLElement>('span')?.textContent ?? '';
  const customerCode = customerMeta.split('·')[0]?.trim() ?? '';
  const customerName = customerCard?.querySelector<HTMLElement>('strong')?.textContent?.trim() ?? '';
  const appointmentId = document.querySelector<HTMLSelectElement>('.sale-context-panel select')?.value ?? '';

  const lines = Array.from(document.querySelectorAll<HTMLElement>('.phase-three-line')).map((row) => {
    const adjustment = row.querySelector<HTMLElement>('.line-adjustments');
    const inputs = adjustment
      ? Array.from(adjustment.querySelectorAll<HTMLInputElement>('input'))
      : [];
    return {
      signature: row.querySelector<HTMLElement>('.line-main strong')?.textContent?.trim() ?? '',
      employeeId: row.querySelector<HTMLSelectElement>('.line-employee-field select')?.value ?? '',
      discountMethod: adjustment?.querySelector<HTMLSelectElement>('fieldset:first-of-type select')?.value ?? 'AMOUNT',
      discountValue: inputs[0]?.value ?? '',
      discountReason: inputs[1]?.value ?? '',
      overridePrice: inputs[2]?.value ?? '',
      overrideReason: inputs[3]?.value ?? '',
    };
  });

  const payments = Array.from(document.querySelectorAll<HTMLElement>('.split-payment-row')).map((row) => {
    const inputs = Array.from(row.querySelectorAll<HTMLInputElement>('input'));
    return {
      methodId: row.querySelector<HTMLSelectElement>('select')?.value ?? '',
      amount: inputs[0]?.value ?? '',
      tenderOrReference: inputs[1]?.value ?? '',
    };
  });

  return { customerCode, customerName, appointmentId, lines, payments };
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

async function restoreSnapshot(snapshot: PosUiSnapshot) {
  try {
    await waitFor(() => document.querySelector('.phase-three-pos'));

    if (snapshot.customerCode || snapshot.customerName) {
      await restoreCustomer(snapshot.customerCode || snapshot.customerName);
    }

    if (snapshot.appointmentId) {
      const appointment = await waitFor(() => {
        const select = document.querySelector<HTMLSelectElement>('.sale-context-panel select');
        return select && Array.from(select.options).some((option) => option.value === snapshot.appointmentId)
          ? select
          : null;
      });
      setControlValue(appointment, snapshot.appointmentId);
      appointment.dispatchEvent(new Event('change', { bubbles: true }));
      await waitFor(() => !appointment.disabled && appointment.value === snapshot.appointmentId);
    }

    await restoreLines(snapshot.lines);

    if (snapshot.payments.length > 0) {
      const calculate = await waitFor(() =>
        document.querySelector<HTMLButtonElement>('.cart-calculate:not(:disabled)'));
      calculate.click();
      await restorePayments(snapshot.payments);
    }
  } catch (error) {
    console.warn('POS held bill UI state could not be fully restored.', error);
  }
}

async function restoreCustomer(searchValue: string) {
  const selected = document.querySelector<HTMLElement>('.selected-customer-card');
  if (selected?.textContent?.includes(searchValue)) return;

  const input = await waitFor(() => {
    const element = document.querySelector<HTMLInputElement>('.customer-search-field input');
    return element && !element.disabled ? element : null;
  });
  setControlValue(input, searchValue);
  input.dispatchEvent(new Event('input', { bubbles: true }));
  input.dispatchEvent(new Event('change', { bubbles: true }));

  const result = await waitFor(() => Array.from(
    document.querySelectorAll<HTMLButtonElement>('.customer-results button'),
  ).find((button) => button.textContent?.includes(searchValue)) ?? null);
  result.click();
  await waitFor(() => document.querySelector('.selected-customer-card'));
}

async function restoreLines(lines: LineUiSnapshot[]) {
  if (lines.length === 0) return;
  await waitFor(() => document.querySelectorAll('.phase-three-line').length >= lines.length);

  for (let index = 0; index < lines.length; index++) {
    const saved = lines[index];
    const row = document.querySelectorAll<HTMLElement>('.phase-three-line')[index];
    if (!row) continue;

    const employee = row.querySelector<HTMLSelectElement>('.line-employee-field select');
    if (employee && saved.employeeId && Array.from(employee.options).some((option) => option.value === saved.employeeId)) {
      setControlValue(employee, saved.employeeId);
      employee.dispatchEvent(new Event('change', { bubbles: true }));
      await pause();
    }

    const adjustment = row.querySelector<HTMLElement>('.line-adjustments');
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
  await waitFor(() => document.querySelector('.split-payment-panel'));

  while (document.querySelectorAll('.split-payment-row').length < payments.length) {
    const add = document.querySelector<HTMLButtonElement>('.split-payment-heading .button-secondary:not(:disabled)');
    if (!add) break;
    add.click();
    await pause();
  }

  for (let index = 0; index < payments.length; index++) {
    const saved = payments[index];
    let row = document.querySelectorAll<HTMLElement>('.split-payment-row')[index];
    if (!row) continue;

    const method = row.querySelector<HTMLSelectElement>('select');
    if (method && saved.methodId && Array.from(method.options).some((option) => option.value === saved.methodId)) {
      setControlValue(method, saved.methodId);
      method.dispatchEvent(new Event('change', { bubbles: true }));
      await pause();
    }

    row = document.querySelectorAll<HTMLElement>('.split-payment-row')[index];
    const inputs = row ? Array.from(row.querySelectorAll<HTMLInputElement>('input')) : [];
    setInput(inputs[0], saved.amount);
    setInput(inputs[1], saved.tenderOrReference);
    await pause();
  }
}

function setInput(input: HTMLInputElement | undefined, value: string) {
  if (!input) return;
  setControlValue(input, value);
  input.dispatchEvent(new Event('input', { bubbles: true }));
  input.dispatchEvent(new Event('change', { bubbles: true }));
}

function setControlValue(element: HTMLInputElement | HTMLSelectElement, value: string) {
  const prototype = element instanceof HTMLSelectElement
    ? HTMLSelectElement.prototype
    : HTMLInputElement.prototype;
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

function readSnapshotMap(storageKey: string): Record<string, PosUiSnapshot> {
  const value = readJson<unknown>(storageKey);
  return value && typeof value === 'object' && !Array.isArray(value)
    ? value as Record<string, PosUiSnapshot>
    : {};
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

function writeJson<T>(storageKey: string, value: T) {
  try {
    window.localStorage.setItem(storageKey, JSON.stringify(value));
  } catch {
    // The main POS flow remains usable when browser storage is unavailable.
  }
}

function removeStorage(storageKey: string) {
  try {
    window.localStorage.removeItem(storageKey);
  } catch {
    // Ignore restricted browser storage.
  }
}

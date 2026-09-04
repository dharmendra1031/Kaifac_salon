import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useReducer,
  useRef,
  useState,
  type ReactNode,
} from 'react';
import type { PosCatalogItem, PosDiscountDraft, PosItemType, PosSaleDraft } from '../../core/types';
import type { HeldCheckoutContext } from '../../shared/types/heldCheckout';
import { parseEntityId } from '../../shared/utils/entityIds';
import { samePosItem, type PosItemIdentity } from '../../shared/utils/itemTypes';

interface CheckoutSessionAdapter {
  capture: () => HeldCheckoutContext;
  reset: () => void;
  restore: (context: HeldCheckoutContext) => void;
}

export interface HeldBillOrigin {
  id: number;
  versionNumber: number;
}

const ACTIVE_DRAFT_STORAGE_PREFIX = 'SALON:pos:active-draft:';
const ACTIVE_HELD_BILL_STORAGE_PREFIX = 'SALON:pos:active-held-bill:';

interface PosSaleContextValue {
  draft: PosSaleDraft;
  heldBillOrigin: HeldBillOrigin | null;
  addItem: (item: PosCatalogItem) => void;
  changeQuantity: (item: PosItemIdentity, quantity: number) => void;
  removeItem: (item: PosItemIdentity) => void;
  setGuestName: (value: string) => void;
  setGuestMobile: (value: string) => void;
  setNotes: (value: string) => void;
  setDiscount: (value: PosDiscountDraft) => void;
  setHeldBillOrigin: (origin: HeldBillOrigin) => void;
  clearHeldBillOrigin: () => void;
  replaceDraft: (draft: PosSaleDraft) => void;
  reset: () => void;
  reconcileCatalog: (items: PosCatalogItem[]) => void;
  captureCheckoutContext: () => HeldCheckoutContext | null;
  resetCheckoutContext: () => void;
  restoreCheckoutContext: (context: HeldCheckoutContext) => void;
  registerCheckoutSessionAdapter: (adapter: CheckoutSessionAdapter | null) => void;
}

type Action =
  | { type: 'branch'; branchId: number }
  | { type: 'add'; item: PosCatalogItem }
  | { type: 'quantity'; item: PosItemIdentity; quantity: number }
  | { type: 'remove'; item: PosItemIdentity }
  | { type: 'guestName'; value: string }
  | { type: 'guestMobile'; value: string }
  | { type: 'notes'; value: string }
  | { type: 'discount'; value: PosDiscountDraft }
  | { type: 'replace'; draft: PosSaleDraft }
  | { type: 'catalog'; items: PosCatalogItem[] }
  | { type: 'reset'; branchId: number };

const emptyDiscount: PosDiscountDraft = {
  calculationMethod: 'AMOUNT',
  valueText: '',
  reason: '',
};

const itemTypes: ReadonlySet<PosItemType> = new Set([
  'SERVICE',
  'PRODUCT',
  'MEMBERSHIP',
  'PACKAGE',
]);

const PosSaleContext = createContext<PosSaleContextValue | null>(null);

export function activeDraftStorageKey(branchId: number): string {
  return `${ACTIVE_DRAFT_STORAGE_PREFIX}${branchId}`;
}

function activeHeldBillStorageKey(branchId: number): string {
  return `${ACTIVE_HELD_BILL_STORAGE_PREFIX}${branchId}`;
}

export function readStoredPosDraft(branchId: number): PosSaleDraft | null {
  const normalized = parseEntityId(branchId);
  if (normalized === null || typeof window === 'undefined') return null;

  try {
    const stored = window.localStorage.getItem(activeDraftStorageKey(normalized));
    if (!stored) return null;
    return sanitizeDraft(JSON.parse(stored) as unknown, normalized);
  } catch {
    return null;
  }
}

function readStoredHeldBillOrigin(branchId: number): HeldBillOrigin | null {
  const normalized = parseEntityId(branchId);
  if (normalized === null || typeof window === 'undefined') return null;

  try {
    const stored = window.localStorage.getItem(activeHeldBillStorageKey(normalized));
    if (!stored) return null;
    const value = JSON.parse(stored) as Partial<HeldBillOrigin>;
    const id = parseEntityId(value.id);
    const versionNumber = Number(value.versionNumber);
    if (id === null || !Number.isInteger(versionNumber) || versionNumber < 1) return null;
    return { id, versionNumber };
  } catch {
    return null;
  }
}

export function writeStoredPosDraft(draft: PosSaleDraft): void {
  if (typeof window === 'undefined') return;
  try {
    window.localStorage.setItem(activeDraftStorageKey(draft.branchId), JSON.stringify(draft));
  } catch {
    // POS remains usable when browser storage is disabled or full.
  }
}

export function clearStoredPosDraft(branchId: number): void {
  if (typeof window === 'undefined') return;
  try {
    window.localStorage.removeItem(activeDraftStorageKey(branchId));
  } catch {
    // POS remains usable when browser storage is disabled.
  }
}

function writeStoredHeldBillOrigin(branchId: number, origin: HeldBillOrigin): void {
  if (typeof window === 'undefined') return;
  try {
    window.localStorage.setItem(activeHeldBillStorageKey(branchId), JSON.stringify(origin));
  } catch {
    // Server remains authoritative; this cache only preserves restore linkage across refreshes.
  }
}

function clearStoredHeldBillOrigin(branchId: number): void {
  if (typeof window === 'undefined') return;
  try {
    window.localStorage.removeItem(activeHeldBillStorageKey(branchId));
  } catch {
    // POS remains usable when browser storage is disabled.
  }
}

function createEmptyDraft(branchId: number): PosSaleDraft {
  const normalized = parseEntityId(branchId);
  if (normalized === null) throw new Error('A branch is required for the POS sale.');
  return {
    branchId: normalized,
    guestName: '',
    guestMobile: '',
    notes: '',
    lines: [],
    discount: { ...emptyDiscount },
  };
}

function createDraft(branchId: number): PosSaleDraft {
  const normalized = parseEntityId(branchId);
  if (normalized === null) throw new Error('A branch is required for the POS sale.');
  return readStoredPosDraft(normalized) ?? createEmptyDraft(normalized);
}

function sanitizeDraft(value: unknown, branchId: number): PosSaleDraft | null {
  if (!value || typeof value !== 'object') return null;
  const candidate = value as Partial<PosSaleDraft> & { branchId?: unknown };
  if (parseEntityId(candidate.branchId) !== branchId || !Array.isArray(candidate.lines))
    return null;

  const lines = candidate.lines.flatMap((line) => {
    const item = sanitizeCatalogItem(line);
    if (!item) return [];
    const quantity = Number((line as { quantity?: unknown }).quantity);
    return [{ ...item, quantity: clampQuantity(item, quantity) }];
  });

  const discount =
    candidate.discount && typeof candidate.discount === 'object'
      ? {
          calculationMethod:
            candidate.discount.calculationMethod === 'PERCENTAGE'
              ? ('PERCENTAGE' as const)
              : ('AMOUNT' as const),
          valueText:
            typeof candidate.discount.valueText === 'string' ? candidate.discount.valueText : '',
          reason: typeof candidate.discount.reason === 'string' ? candidate.discount.reason : '',
        }
      : { ...emptyDiscount };

  return {
    branchId,
    guestName: typeof candidate.guestName === 'string' ? candidate.guestName : '',
    guestMobile: typeof candidate.guestMobile === 'string' ? candidate.guestMobile : '',
    notes: typeof candidate.notes === 'string' ? candidate.notes : '',
    lines,
    discount,
  };
}

function optionalFiniteNumber(value: unknown): number | null | undefined {
  if (value == null) return value as null | undefined;
  const parsed = Number(value);
  return Number.isFinite(parsed) ? parsed : undefined;
}

function sanitizeCatalogItem(value: unknown): PosCatalogItem | null {
  if (!value || typeof value !== 'object') return null;
  const item = value as Partial<PosCatalogItem> & { id?: unknown };
  const id = parseEntityId(item.id);
  if (
    id === null ||
    typeof item.type !== 'string' ||
    !itemTypes.has(item.type as PosItemType) ||
    typeof item.code !== 'string' ||
    typeof item.nameEnglish !== 'string' ||
    typeof item.nameArabic !== 'string' ||
    typeof item.unitOfMeasure !== 'string'
  ) {
    return null;
  }

  const unitPrice = Number(item.unitPrice);
  const availableQuantity = Number(item.availableQuantity);
  if (!Number.isFinite(unitPrice) || unitPrice < 0 || !Number.isFinite(availableQuantity)) {
    return null;
  }

  // Preserve display and benefit metadata when a stored or held sale is restored.
  return {
    id,
    type: item.type as PosItemType,
    code: item.code,
    nameEnglish: item.nameEnglish,
    nameArabic: item.nameArabic,
    unitOfMeasure: item.unitOfMeasure,
    unitPrice,
    availableQuantity,
    trackStock: Boolean(item.trackStock),
    durationMinutes: optionalFiniteNumber(item.durationMinutes),
    validityDays: optionalFiniteNumber(item.validityDays),
    discountPercentage: optionalFiniteNumber(item.discountPercentage),
    includedServiceCount: optionalFiniteNumber(item.includedServiceCount),
  };
}

function clampQuantity(item: PosCatalogItem, quantity: number): number {
  if (!Number.isFinite(quantity) || quantity <= 0) return 1;
  if (item.type === 'PRODUCT' && item.trackStock) {
    return Math.min(quantity, Math.max(item.availableQuantity, 1));
  }
  return quantity;
}

function reducer(state: PosSaleDraft, action: Action): PosSaleDraft {
  switch (action.type) {
    case 'branch':
      return state.branchId === action.branchId ? state : createDraft(action.branchId);
    case 'add': {
      const existing = state.lines.find((line) => samePosItem(line, action.item));
      if (!existing) {
        return { ...state, lines: [...state.lines, { ...action.item, quantity: 1 }] };
      }
      return {
        ...state,
        lines: state.lines.map((line) =>
          samePosItem(line, action.item)
            ? { ...line, quantity: clampQuantity(line, line.quantity + 1) }
            : line,
        ),
      };
    }
    case 'quantity':
      return {
        ...state,
        lines: state.lines.map((line) =>
          samePosItem(line, action.item)
            ? { ...line, quantity: clampQuantity(line, action.quantity) }
            : line,
        ),
      };
    case 'remove':
      return { ...state, lines: state.lines.filter((line) => !samePosItem(line, action.item)) };
    case 'guestName':
      return { ...state, guestName: action.value };
    case 'guestMobile':
      return { ...state, guestMobile: action.value };
    case 'notes':
      return { ...state, notes: action.value };
    case 'discount':
      return { ...state, discount: action.value };
    case 'replace':
      return sanitizeDraft(action.draft, state.branchId) ?? state;
    case 'catalog': {
      const latest = new Map(action.items.map((item) => [`${item.type}:${item.id}`, item]));
      const lines = state.lines.flatMap((line) => {
        const item = latest.get(`${line.type}:${line.id}`);
        if (!item) return [line];
        if (item.type === 'PRODUCT' && item.trackStock && item.availableQuantity <= 0) return [];
        return [{ ...item, quantity: clampQuantity(item, line.quantity) }];
      });
      return { ...state, lines };
    }
    case 'reset':
      return createEmptyDraft(action.branchId);
  }
}

export function PosSaleProvider({ branchId, children }: { branchId: number; children: ReactNode }) {
  const [draft, dispatch] = useReducer(reducer, branchId, createDraft);
  const [heldBillOrigin, setHeldBillOriginState] = useState<HeldBillOrigin | null>(() =>
    readStoredHeldBillOrigin(branchId),
  );
  const checkoutSessionAdapterRef = useRef<CheckoutSessionAdapter | null>(null);

  useEffect(() => {
    dispatch({ type: 'branch', branchId });
    setHeldBillOriginState(readStoredHeldBillOrigin(branchId));
  }, [branchId]);

  const addItem = useCallback((item: PosCatalogItem) => {
    if (item.type === 'PRODUCT' && item.trackStock && item.availableQuantity <= 0) return;
    dispatch({ type: 'add', item });
  }, []);

  useEffect(() => {
    writeStoredPosDraft(draft);
  }, [draft]);

  const changeQuantity = useCallback((item: PosItemIdentity, quantity: number) => {
    dispatch({ type: 'quantity', item, quantity });
  }, []);

  const removeItem = useCallback((item: PosItemIdentity) => {
    dispatch({ type: 'remove', item });
  }, []);

  const reconcileCatalog = useCallback((items: PosCatalogItem[]) => {
    dispatch({ type: 'catalog', items });
  }, []);

  const clearHeldBillOrigin = useCallback(() => {
    clearStoredHeldBillOrigin(draft.branchId);
    setHeldBillOriginState(null);
  }, [draft.branchId]);

  const setHeldBillOrigin = useCallback(
    (origin: HeldBillOrigin) => {
      writeStoredHeldBillOrigin(draft.branchId, origin);
      setHeldBillOriginState(origin);
    },
    [draft.branchId],
  );

  const reset = useCallback(() => {
    clearStoredHeldBillOrigin(draft.branchId);
    setHeldBillOriginState(null);
    dispatch({ type: 'reset', branchId: draft.branchId });
    checkoutSessionAdapterRef.current?.reset();
  }, [draft.branchId]);

  const registerCheckoutSessionAdapter = useCallback((adapter: CheckoutSessionAdapter | null) => {
    checkoutSessionAdapterRef.current = adapter;
  }, []);

  const captureCheckoutContext = useCallback(
    () => checkoutSessionAdapterRef.current?.capture() ?? null,
    [],
  );

  const restoreCheckoutContext = useCallback((context: HeldCheckoutContext) => {
    checkoutSessionAdapterRef.current?.restore(context);
  }, []);

  const resetCheckoutContext = useCallback(() => {
    checkoutSessionAdapterRef.current?.reset();
  }, []);

  const value = useMemo<PosSaleContextValue>(
    () => ({
      draft,
      heldBillOrigin,
      addItem,
      changeQuantity,
      captureCheckoutContext,
      clearHeldBillOrigin,
      removeItem,
      reconcileCatalog,
      registerCheckoutSessionAdapter,
      resetCheckoutContext,
      replaceDraft: (next) => dispatch({ type: 'replace', draft: next }),
      setGuestName: (next) => dispatch({ type: 'guestName', value: next }),
      setGuestMobile: (next) => dispatch({ type: 'guestMobile', value: next }),
      setNotes: (next) => dispatch({ type: 'notes', value: next }),
      setDiscount: (next) => dispatch({ type: 'discount', value: next }),
      setHeldBillOrigin,
      reset,
      restoreCheckoutContext,
    }),
    [
      addItem,
      captureCheckoutContext,
      changeQuantity,
      clearHeldBillOrigin,
      draft,
      heldBillOrigin,
      reconcileCatalog,
      registerCheckoutSessionAdapter,
      removeItem,
      reset,
      resetCheckoutContext,
      restoreCheckoutContext,
      setHeldBillOrigin,
    ],
  );

  return <PosSaleContext.Provider value={value}>{children}</PosSaleContext.Provider>;
}

export function usePosSale(): PosSaleContextValue {
  const value = useContext(PosSaleContext);
  if (!value) throw new Error('usePosSale must be used inside PosSaleProvider.');
  return value;
}

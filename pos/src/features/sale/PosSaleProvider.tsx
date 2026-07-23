import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useReducer,
  type ReactNode,
} from 'react';
import type {
  PosCatalogItem,
  PosDiscountDraft,
  PosSaleDraft,
} from '../../core/types';

interface PosSaleContextValue {
  draft: PosSaleDraft;
  addItem: (item: PosCatalogItem) => void;
  changeQuantity: (itemId: string, quantity: number) => void;
  removeItem: (itemId: string) => void;
  setGuestName: (value: string) => void;
  setGuestMobile: (value: string) => void;
  setNotes: (value: string) => void;
  setDiscount: (value: PosDiscountDraft) => void;
  reset: () => void;
}

type Action =
  | { type: 'branch'; branchId: string }
  | { type: 'add'; item: PosCatalogItem }
  | { type: 'quantity'; itemId: string; quantity: number }
  | { type: 'remove'; itemId: string }
  | { type: 'guestName'; value: string }
  | { type: 'guestMobile'; value: string }
  | { type: 'notes'; value: string }
  | { type: 'discount'; value: PosDiscountDraft }
  | { type: 'reset'; branchId: string };

const emptyDiscount: PosDiscountDraft = {
  calculationMethod: 'AMOUNT',
  valueText: '',
  reason: '',
};

const PosSaleContext = createContext<PosSaleContextValue | null>(null);

function createDraft(branchId: string): PosSaleDraft {
  const normalized = branchId.trim();
  if (!normalized) throw new Error('A branch is required for the POS sale.');
  return {
    branchId: normalized,
    guestName: '',
    guestMobile: '',
    notes: '',
    lines: [],
    discount: emptyDiscount,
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
      const existing = state.lines.find((line) => line.id === action.item.id);
      if (!existing) {
        return { ...state, lines: [...state.lines, { ...action.item, quantity: 1 }] };
      }
      return {
        ...state,
        lines: state.lines.map((line) => line.id === action.item.id
          ? { ...line, quantity: clampQuantity(line, line.quantity + 1) }
          : line),
      };
    }
    case 'quantity':
      return {
        ...state,
        lines: state.lines.map((line) => line.id === action.itemId
          ? { ...line, quantity: clampQuantity(line, action.quantity) }
          : line),
      };
    case 'remove':
      return { ...state, lines: state.lines.filter((line) => line.id !== action.itemId) };
    case 'guestName':
      return { ...state, guestName: action.value };
    case 'guestMobile':
      return { ...state, guestMobile: action.value };
    case 'notes':
      return { ...state, notes: action.value };
    case 'discount':
      return { ...state, discount: action.value };
    case 'reset':
      return createDraft(action.branchId);
  }
}

export function PosSaleProvider({
  branchId,
  children,
}: {
  branchId: string;
  children: ReactNode;
}) {
  const [draft, dispatch] = useReducer(reducer, branchId, createDraft);

  useEffect(() => {
    dispatch({ type: 'branch', branchId });
  }, [branchId]);

  const addItem = useCallback((item: PosCatalogItem) => {
    if (item.type === 'PRODUCT' && item.trackStock && item.availableQuantity <= 0) return;
    dispatch({ type: 'add', item });
  }, []);
  const changeQuantity = useCallback((itemId: string, quantity: number) => {
    dispatch({ type: 'quantity', itemId, quantity });
  }, []);
  const removeItem = useCallback((itemId: string) => {
    dispatch({ type: 'remove', itemId });
  }, []);
  const reset = useCallback(() => {
    dispatch({ type: 'reset', branchId: draft.branchId });
  }, [draft.branchId]);

  const value = useMemo<PosSaleContextValue>(() => ({
    draft,
    addItem,
    changeQuantity,
    removeItem,
    setGuestName: (next) => dispatch({ type: 'guestName', value: next }),
    setGuestMobile: (next) => dispatch({ type: 'guestMobile', value: next }),
    setNotes: (next) => dispatch({ type: 'notes', value: next }),
    setDiscount: (next) => dispatch({ type: 'discount', value: next }),
    reset,
  }), [addItem, changeQuantity, draft, removeItem, reset]);

  return <PosSaleContext.Provider value={value}>{children}</PosSaleContext.Provider>;
}

export function usePosSale(): PosSaleContextValue {
  const value = useContext(PosSaleContext);
  if (!value) throw new Error('usePosSale must be used inside PosSaleProvider.');
  return value;
}

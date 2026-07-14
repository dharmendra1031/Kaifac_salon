import { createContext, useContext, useMemo, useReducer, type ReactNode } from 'react';
import type {
  PosCustomerSelection,
  PosPaymentDraft,
  PosProductLineDraft,
  PosSaleDraft,
  PosServiceLineDraft,
} from '../../core/types';

interface PosSaleContextValue {
  draft: PosSaleDraft;
  selectCustomer: (customer: PosCustomerSelection | null) => void;
  addService: (line: PosServiceLineDraft) => void;
  addProduct: (line: PosProductLineDraft) => void;
  addPayment: (payment: PosPaymentDraft) => void;
  setBranch: (branchId: string) => void;
  reset: () => void;
}

type Action =
  | { type: 'branch'; branchId: string }
  | { type: 'customer'; customer: PosCustomerSelection | null }
  | { type: 'service'; line: PosServiceLineDraft }
  | { type: 'product'; line: PosProductLineDraft }
  | { type: 'payment'; payment: PosPaymentDraft }
  | { type: 'reset'; branchId: string };

const PosSaleContext = createContext<PosSaleContextValue | null>(null);

function createDraft(branchId: string): PosSaleDraft {
  return {
    branchId,
    customer: null,
    services: [],
    products: [],
    payments: [],
    discountCode: '',
    notes: '',
  };
}

function reducer(state: PosSaleDraft, action: Action): PosSaleDraft {
  switch (action.type) {
    case 'branch':
      return { ...state, branchId: action.branchId };
    case 'customer':
      return { ...state, customer: action.customer };
    case 'service':
      return { ...state, services: [...state.services, action.line] };
    case 'product':
      return { ...state, products: [...state.products, action.line] };
    case 'payment':
      return { ...state, payments: [...state.payments, action.payment] };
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

  const value = useMemo<PosSaleContextValue>(
    () => ({
      draft,
      selectCustomer: (customer) => dispatch({ type: 'customer', customer }),
      addService: (line) => dispatch({ type: 'service', line }),
      addProduct: (line) => dispatch({ type: 'product', line }),
      addPayment: (payment) => dispatch({ type: 'payment', payment }),
      setBranch: (nextBranchId) => dispatch({ type: 'branch', branchId: nextBranchId }),
      reset: () => dispatch({ type: 'reset', branchId: draft.branchId }),
    }),
    [draft],
  );

  return <PosSaleContext.Provider value={value}>{children}</PosSaleContext.Provider>;
}

export function usePosSale(): PosSaleContextValue {
  const value = useContext(PosSaleContext);
  if (!value) throw new Error('usePosSale must be used inside PosSaleProvider.');
  return value;
}

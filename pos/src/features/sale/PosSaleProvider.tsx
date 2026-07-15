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

function normalizeRequired(value: string, fieldName: string): string {
  const normalized = value.trim();
  if (!normalized) throw new Error(`${fieldName} is required.`);
  return normalized;
}

function validateQuantity(quantity: number): number {
  if (!Number.isFinite(quantity) || !Number.isInteger(quantity) || quantity <= 0) {
    throw new Error('POS line quantity must be a positive whole number.');
  }
  return quantity;
}

function createDraft(branchId: string): PosSaleDraft {
  return {
    branchId: normalizeRequired(branchId, 'Branch'),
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
      return state.branchId === action.branchId ? state : createDraft(action.branchId);
    case 'customer':
      return { ...state, customer: action.customer };
    case 'service':
      if (state.services.some((line) => line.lineId === action.line.lineId)) return state;
      return { ...state, services: [...state.services, action.line] };
    case 'product':
      if (state.products.some((line) => line.lineId === action.line.lineId)) return state;
      return { ...state, products: [...state.products, action.line] };
    case 'payment':
      if (state.payments.some((payment) => payment.paymentId === action.payment.paymentId)) return state;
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
  const normalizedBranchId = normalizeRequired(branchId, 'Branch');
  const [draft, dispatch] = useReducer(reducer, normalizedBranchId, createDraft);

  useEffect(() => {
    dispatch({ type: 'branch', branchId: normalizedBranchId });
  }, [normalizedBranchId]);

  const selectCustomer = useCallback((customer: PosCustomerSelection | null) => {
    if (!customer) {
      dispatch({ type: 'customer', customer: null });
      return;
    }
    dispatch({
      type: 'customer',
      customer: {
        ...customer,
        id: normalizeRequired(customer.id, 'Customer id'),
        code: normalizeRequired(customer.code, 'Customer code'),
        fullName: normalizeRequired(customer.fullName, 'Customer name'),
        mobile: customer.mobile.trim(),
      },
    });
  }, []);

  const addService = useCallback((line: PosServiceLineDraft) => {
    dispatch({
      type: 'service',
      line: {
        ...line,
        lineId: normalizeRequired(line.lineId, 'Service line id'),
        serviceId: normalizeRequired(line.serviceId, 'Service id'),
        name: normalizeRequired(line.name, 'Service name'),
        quantity: validateQuantity(line.quantity),
      },
    });
  }, []);

  const addProduct = useCallback((line: PosProductLineDraft) => {
    dispatch({
      type: 'product',
      line: {
        ...line,
        lineId: normalizeRequired(line.lineId, 'Product line id'),
        productId: normalizeRequired(line.productId, 'Product id'),
        name: normalizeRequired(line.name, 'Product name'),
        barcode: line.barcode?.trim() || null,
        quantity: validateQuantity(line.quantity),
      },
    });
  }, []);

  const addPayment = useCallback((payment: PosPaymentDraft) => {
    dispatch({
      type: 'payment',
      payment: {
        ...payment,
        paymentId: normalizeRequired(payment.paymentId, 'Payment id'),
        methodCode: normalizeRequired(payment.methodCode, 'Payment method'),
        amountText: normalizeRequired(payment.amountText, 'Payment amount'),
        reference: payment.reference.trim(),
      },
    });
  }, []);

  const setBranch = useCallback((nextBranchId: string) => {
    dispatch({ type: 'branch', branchId: normalizeRequired(nextBranchId, 'Branch') });
  }, []);

  const reset = useCallback(() => {
    dispatch({ type: 'reset', branchId: draft.branchId });
  }, [draft.branchId]);

  const value = useMemo<PosSaleContextValue>(
    () => ({
      draft,
      selectCustomer,
      addService,
      addProduct,
      addPayment,
      setBranch,
      reset,
    }),
    [addPayment, addProduct, addService, draft, reset, selectCustomer, setBranch],
  );

  return <PosSaleContext.Provider value={value}>{children}</PosSaleContext.Provider>;
}

export function usePosSale(): PosSaleContextValue {
  const value = useContext(PosSaleContext);
  if (!value) throw new Error('usePosSale must be used inside PosSaleProvider.');
  return value;
}

import { useEffect, useRef, useState } from 'react';
import type { PosCustomerSummary, PosSession } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';
import type { PosOperationsCopy } from '../../shared/types/posOperations';

export type BenefitCustomer = Pick<PosCustomerSummary, 'id' | 'code' | 'fullName' | 'mobile'>;

export type CustomerBenefits = {
  customer: BenefitCustomer;
  loyalty: {
    currentPoints: number;
    lastTransactionAtUtc: string | null;
  };
  memberships: Array<{
    id: number;
    membershipPlanId: number;
    code: string;
    nameEnglish: string;
    nameArabic: string;
    discountPercentageSnapshot: number;
    startDate: string;
    expiryDate: string;
    status: string;
  }>;
  packages: Array<{
    id: number;
    servicePackageId: number;
    code: string;
    nameEnglish: string;
    nameArabic: string;
    startDate: string;
    expiryDate: string;
    status: string;
    balances: Array<{
      serviceId: number;
      serviceNameEnglish: string;
      serviceNameArabic: string;
      allowedQuantitySnapshot: number;
      consumedQuantity: number;
      remainingQuantity: number;
    }>;
  }>;
};

export function useCustomerBenefits({
  branchId,
  copy,
  enabled,
  session,
}: {
  branchId: number;
  copy: PosOperationsCopy;
  enabled: boolean;
  session: PosSession;
}) {
  const [search, setSearch] = useState('');
  const [results, setResults] = useState<BenefitCustomer[]>([]);
  const [selectedCustomer, setSelectedCustomer] = useState<BenefitCustomer | null>(null);
  const [benefits, setBenefits] = useState<CustomerBenefits | null>(null);
  const [isSearching, setIsSearching] = useState(false);
  const [isLoading, setIsLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const requestSequence = useRef(0);

  useEffect(
    () => () => {
      requestSequence.current += 1;
    },
    [],
  );

  useEffect(() => {
    requestSequence.current += 1;
    setSearch('');
    setResults([]);
    setSelectedCustomer(null);
    setBenefits(null);
    setIsSearching(false);
    setIsLoading(false);
    setError(null);
  }, [branchId]);

  useEffect(() => {
    const query = search.trim();
    if (!enabled || selectedCustomer || query.length < 2) {
      setResults([]);
      setIsSearching(false);
      return;
    }

    const controller = new AbortController();
    const timer = window.setTimeout(() => {
      void searchCustomers(query, controller.signal);
    }, 300);
    return () => {
      window.clearTimeout(timer);
      controller.abort();
    };
  }, [enabled, search, selectedCustomer, session.accessToken, branchId]);

  async function searchCustomers(query: string, signal: AbortSignal) {
    setIsSearching(true);
    setError(null);
    try {
      const next = await apiRequest<BenefitCustomer[]>(
        `/api/pos/customers?branchId=${encodeURIComponent(branchId)}&search=${encodeURIComponent(query)}&limit=10`,
        { signal },
        session.accessToken,
      );
      if (!signal.aborted) setResults(next);
    } catch (caught: unknown) {
      if (!signal.aborted) {
        setResults([]);
        setError(errorMessage(caught, copy.benefitsLoadFailed));
      }
    } finally {
      if (!signal.aborted) setIsSearching(false);
    }
  }

  async function selectCustomer(customer: BenefitCustomer) {
    setSelectedCustomer(customer);
    setSearch('');
    setResults([]);
    await load(customer);
  }

  async function load(customer = selectedCustomer) {
    if (!customer) return;
    const requestId = ++requestSequence.current;
    setIsLoading(true);
    setError(null);
    try {
      const next = await apiRequest<CustomerBenefits>(
        `/api/pos/customer-benefits?branchId=${encodeURIComponent(branchId)}&customerId=${encodeURIComponent(customer.id)}`,
        {},
        session.accessToken,
      );
      if (requestSequence.current === requestId) setBenefits(next);
    } catch (caught: unknown) {
      if (requestSequence.current === requestId) {
        setBenefits(null);
        setError(errorMessage(caught, copy.benefitsLoadFailed));
      }
    } finally {
      if (requestSequence.current === requestId) setIsLoading(false);
    }
  }

  function clearCustomer() {
    requestSequence.current += 1;
    setIsLoading(false);
    setSelectedCustomer(null);
    setBenefits(null);
    setSearch('');
    setResults([]);
    setError(null);
  }

  return {
    benefits,
    clearCustomer,
    error,
    isLoading,
    isSearching,
    load,
    results,
    search,
    selectedCustomer,
    selectCustomer,
    setSearch,
  };
}

function errorMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback;
}

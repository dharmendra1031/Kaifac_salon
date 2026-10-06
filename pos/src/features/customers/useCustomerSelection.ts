import { useEffect, useState } from 'react';
import type { PosCustomerSummary } from '../../core/types';
import type { SelectedCustomer } from './customerTypes';
import { errorMessage } from '../../shared/utils/errors';
import { searchPosCustomers } from './customerApi';

export function useCustomerSelection({
  accessToken,
  searchFailedMessage,
  setGuestMobile,
  setGuestName,
  walkInCustomer,
}: {
  accessToken: string;
  searchFailedMessage: string;
  setGuestMobile: (value: string) => void;
  setGuestName: (value: string) => void;
  walkInCustomer: string;
}) {
  const [search, setSearch] = useState('');
  const [results, setResults] = useState<PosCustomerSummary[]>([]);
  const [selectedCustomer, setSelectedCustomer] = useState<SelectedCustomer | null>(null);
  const [isSearching, setIsSearching] = useState(false);
  const [searchError, setSearchError] = useState<string | null>(null);

  useEffect(() => {
    const query = search.trim();
    if (query.length < 2) {
      setResults([]);
      setSearchError(null);
      setIsSearching(false);
      return;
    }

    const controller = new AbortController();
    setResults([]);
    const timer = window.setTimeout(() => void searchCustomers(query, controller.signal), 300);
    return () => {
      window.clearTimeout(timer);
      controller.abort();
    };
  }, [search, accessToken]);

  async function searchCustomers(query: string, signal: AbortSignal) {
    setIsSearching(true);
    setSearchError(null);
    try {
      const result = await searchPosCustomers(accessToken, query, signal);
      if (!signal.aborted) setResults(result.items.filter((customer) => customer.isActive));
    } catch (caught: unknown) {
      if (signal.aborted) return;
      setResults([]);
      setSearchError(errorMessage(caught, searchFailedMessage));
    } finally {
      if (!signal.aborted) setIsSearching(false);
    }
  }

  function applyIdentity(
    customerId: number | null,
    code: string,
    name: string,
    mobile: string | null,
  ) {
    setSelectedCustomer(
      customerId ? { id: customerId, code, fullName: name, mobile: mobile ?? '' } : null,
    );
    setGuestName(name || walkInCustomer);
    setGuestMobile(mobile ?? '');
    setSearch('');
    setResults([]);
  }

  function select(customer: PosCustomerSummary) {
    applyIdentity(customer.id, customer.code, customer.fullName, customer.mobile);
  }

  function clear() {
    setSelectedCustomer(null);
    setSearch('');
    setResults([]);
    setSearchError(null);
    setGuestName(walkInCustomer);
    setGuestMobile('');
  }

  function reset() {
    setSelectedCustomer(null);
    setSearch('');
    setResults([]);
    setSearchError(null);
    setIsSearching(false);
  }

  return {
    applyIdentity,
    clear,
    isSearching,
    reset,
    results,
    search,
    searchError,
    select,
    selectedCustomer,
    setSearch,
  };
}

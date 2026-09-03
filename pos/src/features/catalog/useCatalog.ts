import { useEffect, useMemo, useRef, useState } from 'react';
import type { PosCatalogItem, PosItemType } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';
import { isAbortError } from '../../shared/utils/errors';
import { mergeCatalogItems } from './catalogUtils';

export function useCatalog({
  accessToken,
  branchId,
  locale,
}: {
  accessToken: string;
  branchId: number;
  locale: string;
}) {
  const [catalog, setCatalog] = useState<PosCatalogItem[]>([]);
  const [catalogSearchResults, setCatalogSearchResults] = useState<PosCatalogItem[] | null>(null);
  const [search, setSearch] = useState('');
  const [typeFilter, setTypeFilter] = useState<'ALL' | PosItemType>('ALL');
  const [isSearchingCatalog, setIsSearchingCatalog] = useState(false);
  const [lastAddedItemKey, setLastAddedItemKey] = useState<string | null>(null);
  const requestSequenceRef = useRef(0);

  useEffect(() => {
    const query = search.trim();
    const requestSequence = ++requestSequenceRef.current;
    setCatalogSearchResults(null);
    if (query.length < 2) {
      setIsSearchingCatalog(false);
      return;
    }

    const controller = new AbortController();
    const timer = window.setTimeout(async () => {
      setIsSearchingCatalog(true);
      try {
        const result = await apiRequest<PosCatalogItem[]>(
          `/api/pos/catalog?branchId=${encodeURIComponent(branchId)}&limit=200&search=${encodeURIComponent(query)}`,
          { signal: controller.signal },
          accessToken,
        );
        if (!controller.signal.aborted && requestSequence === requestSequenceRef.current) {
          setCatalogSearchResults(result);
        }
      } catch (caught: unknown) {
        if (
          controller.signal.aborted ||
          isAbortError(caught) ||
          requestSequence !== requestSequenceRef.current
        )
          return;
        setCatalogSearchResults(null);
      } finally {
        if (!controller.signal.aborted && requestSequence === requestSequenceRef.current) {
          setIsSearchingCatalog(false);
        }
      }
    }, 250);

    return () => {
      window.clearTimeout(timer);
      controller.abort();
    };
  }, [accessToken, branchId, search]);

  const displayCatalog = catalogSearchResults ?? catalog;
  const filteredCatalog = useMemo(() => {
    const normalized = catalogSearchResults ? '' : search.trim().toLocaleLowerCase(locale);
    return displayCatalog.filter((item) => {
      if (typeFilter !== 'ALL' && item.type !== typeFilter) return false;
      if (!normalized) return true;
      return [item.code, item.nameEnglish, item.nameArabic].some((value) =>
        value.toLocaleLowerCase(locale).includes(normalized),
      );
    });
  }, [catalog, catalogSearchResults, displayCatalog, locale, search, typeFilter]);

  function mergeIntoCatalog(items: PosCatalogItem[]) {
    setCatalog((current) => mergeCatalogItems(current, items));
  }

  function markCatalogItemAdded(item: PosCatalogItem) {
    const itemKey = `${item.type}-${item.id}`;
    setLastAddedItemKey(itemKey);
    window.setTimeout(() => {
      setLastAddedItemKey((current) => (current === itemKey ? null : current));
    }, 900);
  }

  function resetCatalogUi() {
    requestSequenceRef.current += 1;
    setCatalogSearchResults(null);
    setIsSearchingCatalog(false);
    setSearch('');
    setTypeFilter('ALL');
  }

  return {
    catalog,
    catalogSearchResults,
    displayCatalog,
    filteredCatalog,
    isSearchingCatalog,
    lastAddedItemKey,
    markCatalogItemAdded,
    mergeIntoCatalog,
    resetCatalogUi,
    search,
    setCatalog,
    setCatalogSearchResults,
    setSearch,
    setTypeFilter,
    typeFilter,
  };
}

import { useEffect, useRef, useState } from 'react';
import type { PosLocale } from '../../core/locale';
import type { PosCatalogItem, PosSession } from '../../core/types';
import { apiRequest } from '../../shared/api/apiClient';
import type { PosOperationsCopy } from '../../shared/types/posOperations';
import { POS_ADD_ITEM_EVENT } from '../sale/PosSaleProvider';

export function useBarcode(session: PosSession, branchId: number, locale: PosLocale, copy: PosOperationsCopy) {
  const [value, setValue] = useState('');
  const [matches, setMatches] = useState<PosCatalogItem[]>([]);
  const [isScanning, setIsScanning] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  useEffect(() => {
    setValue('');
    setMatches([]);
    setError(null);
    setNotice(null);
  }, [branchId]);

  function focus() {
    window.setTimeout(() => inputRef.current?.focus(), 0);
  }

  async function submit() {
    const query = value.trim();
    if (!query) return;

    setIsScanning(true);
    setError(null);
    setNotice(null);
    setMatches([]);
    try {
      const result = await apiRequest<PosCatalogItem[]>(
        `/api/pos/catalog?branchId=${encodeURIComponent(branchId)}&search=${encodeURIComponent(query)}&limit=20`,
        {},
        session.accessToken,
      );
      const exactCode = result.filter((item) =>
        item.code.localeCompare(query, undefined, { sensitivity: 'accent' }) === 0);
      const next = exactCode.length > 0 ? exactCode : result;
      if (next.length === 1) addItem(next[0]);
      else if (next.length > 1) {
        setMatches(next);
        setNotice(copy.multipleMatches);
      } else setError(copy.noBarcodeMatch);
    } catch (caught: unknown) {
      setError(errorMessage(caught, copy.scanFailed));
    } finally {
      setIsScanning(false);
    }
  }

  function addItem(item: PosCatalogItem) {
    if (item.type === 'PRODUCT' && item.trackStock && item.availableQuantity <= 0) {
      setError(copy.outOfStock);
      return;
    }
    window.dispatchEvent(new CustomEvent<PosCatalogItem>(POS_ADD_ITEM_EVENT, { detail: item }));
    setValue('');
    setMatches([]);
    setError(null);
    setNotice(`${localName(item, locale)} · ${copy.addedToCart}`);
    focus();
  }

  return { addItem, error, focus, inputRef, isScanning, matches, notice, setValue, submit, value };
}

function localName(item: PosCatalogItem, locale: PosLocale): string {
  if (locale === 'ar' && item.nameArabic.trim()) return item.nameArabic;
  return item.nameEnglish;
}

function errorMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback;
}

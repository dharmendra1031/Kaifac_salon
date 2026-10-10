import { useEffect, useState } from 'react';
import { getInvoices } from './invoiceApi';

export function useLatestInvoiceNumber(
  branchId: number,
  todayLocalDate: string,
  accessToken: string,
  completedInvoiceNumber?: string,
) {
  const [number, setNumber] = useState<string | null>(null);
  const [error, setError] = useState(false);

  useEffect(() => {
    let active = true;
    const refresh = () => {
      if (!todayLocalDate) return;
      void getInvoices(
        { branchId, from: todayLocalDate, to: todayLocalDate, page: 1, search: '' },
        accessToken,
      )
        .then((page) => {
          if (!active) return;
          setNumber(page.items[0]?.invoiceNumber ?? null);
          setError(false);
        })
        .catch(() => {
          if (active) setError(true);
        });
    };

    setNumber(completedInvoiceNumber ?? null);
    setError(false);
    refresh();
    window.addEventListener('focus', refresh);
    return () => {
      active = false;
      window.removeEventListener('focus', refresh);
    };
  }, [branchId, todayLocalDate, accessToken, completedInvoiceNumber]);

  return { number, error };
}

import { useEffect, useRef, useState } from 'react';
import type { PosCatalogItem, PosSaleDraft } from '../../core/types';
import type { BillOptionsDraft } from '../cart/cartTypes';
import type { MobileView } from './checkoutTypes';

/** Owns transient checkout presentation state; no API or business rules belong here. */
export function useCheckoutUiState(draft: Pick<PosSaleDraft, 'discount' | 'notes'>) {
  const searchInputRef = useRef<HTMLInputElement>(null);
  const appointmentSelectRef = useRef<HTMLSelectElement>(null);
  const billOptionsLauncherRef = useRef<HTMLButtonElement>(null);
  const billOptionsDialogRef = useRef<HTMLElement>(null);

  const [validationAttempted, setValidationAttempted] = useState(false);
  const [isPaymentReviewOpen, setIsPaymentReviewOpen] = useState(false);
  const [isCustomerPanelOpen, setIsCustomerPanelOpen] = useState(false);
  const [isCartOptionsOpen, setIsCartOptionsOpen] = useState(false);
  const [billOptionsDraft, setBillOptionsDraft] = useState<BillOptionsDraft>(() => ({
    discount: { ...draft.discount },
    notes: draft.notes,
  }));
  const [billOptionsError, setBillOptionsError] = useState<string | null>(null);
  const [isPaymentOpen, setIsPaymentOpen] = useState(false);
  const [mobileView, setMobileView] = useState<MobileView>('catalog');
  const [isNewCustomerOpen, setIsNewCustomerOpen] = useState(false);
  const [isOnline, setIsOnline] = useState(() => navigator.onLine);
  const [pendingCustomerRequiredItem, setPendingCustomerRequiredItem] =
    useState<PosCatalogItem | null>(null);

  useEffect(() => {
    const updateOnlineState = () => setIsOnline(navigator.onLine);
    window.addEventListener('online', updateOnlineState);
    window.addEventListener('offline', updateOnlineState);
    return () => {
      window.removeEventListener('online', updateOnlineState);
      window.removeEventListener('offline', updateOnlineState);
    };
  }, []);

  useEffect(() => {
    if (!isCartOptionsOpen) return;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';
    const frame = window.requestAnimationFrame(() => {
      const firstField = billOptionsDialogRef.current?.querySelector<HTMLElement>(
        'select:not(:disabled), input:not(:disabled), textarea:not(:disabled)',
      );
      (firstField ?? billOptionsDialogRef.current)?.focus();
    });
    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        event.preventDefault();
        setBillOptionsError(null);
        setIsCartOptionsOpen(false);
        return;
      }
      if (event.key !== 'Tab' || !billOptionsDialogRef.current) return;
      const focusable = Array.from(
        billOptionsDialogRef.current.querySelectorAll<HTMLElement>(
          'button:not(:disabled), select:not(:disabled), input:not(:disabled), textarea:not(:disabled), [tabindex]:not([tabindex="-1"])',
        ),
      );
      if (focusable.length === 0) return;
      const first = focusable[0];
      const last = focusable[focusable.length - 1];
      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };
    document.addEventListener('keydown', handleKeyDown);
    return () => {
      window.cancelAnimationFrame(frame);
      document.removeEventListener('keydown', handleKeyDown);
      document.body.style.overflow = previousOverflow;
      billOptionsLauncherRef.current?.focus();
    };
  }, [isCartOptionsOpen]);

  return {
    appointmentSelectRef,
    billOptionsDialogRef,
    billOptionsDraft,
    billOptionsError,
    billOptionsLauncherRef,
    isCartOptionsOpen,
    isCustomerPanelOpen,
    isNewCustomerOpen,
    isOnline,
    isPaymentOpen,
    isPaymentReviewOpen,
    mobileView,
    pendingCustomerRequiredItem,
    searchInputRef,
    setBillOptionsDraft,
    setBillOptionsError,
    setIsCartOptionsOpen,
    setIsCustomerPanelOpen,
    setIsNewCustomerOpen,
    setIsPaymentOpen,
    setIsPaymentReviewOpen,
    setMobileView,
    setPendingCustomerRequiredItem,
    setValidationAttempted,
    validationAttempted,
  };
}

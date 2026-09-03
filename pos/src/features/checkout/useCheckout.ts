import { usePosSale } from '../sale/PosSaleProvider';

/**
 * Checkout draft/cart state ka public hook.
 * Payment, catalog aur customer logic is hook me mix nahi karna; unke apne feature hooks honge.
 */
export function useCheckout() {
  return usePosSale();
}

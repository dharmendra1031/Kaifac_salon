import {
  BarcodeIcon,
  CartIcon,
  PauseIcon,
  PaymentIcon,
  SplitIcon,
} from '../../shared/components/PosIcons';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';
import { posToolsTranslations } from '../../core/i18n';
import { usePosLocale } from '../../core/locale';

export interface PosSidebarProps {
  copy: CheckoutCopy;
  mobileView: 'catalog' | 'cart';
  productsEnabled: boolean;
  onCart: () => void;
  onCatalog: () => void;
  onOpenInvoices: () => void;
  onOpenTools: (tab: 'held' | 'barcode') => void;
}

/** Small-screen checkout navigation. */
export function PosSidebar({
  copy,
  mobileView,
  productsEnabled,
  onCart,
  onCatalog,
  onOpenInvoices,
  onOpenTools,
}: PosSidebarProps) {
  const { locale } = usePosLocale();
  const toolsLabel = posToolsTranslations[locale].tools;
  return (
    <aside className="figma-pos-rail" aria-label={copy.posNavigation}>
      <nav>
        <button
          aria-label={copy.checkout}
          aria-current={mobileView === 'catalog' ? 'page' : undefined}
          className={mobileView === 'catalog' ? 'is-active' : undefined}
          onClick={onCatalog}
          title={copy.checkout}
          type="button"
        >
          <PaymentIcon />
          <span>{copy.checkout}</span>
        </button>
        <button
          aria-label={copy.cart}
          aria-current={mobileView === 'cart' ? 'page' : undefined}
          className={`pos-sidebar__mobile-cart ${mobileView === 'cart' ? 'is-active' : ''}`}
          onClick={onCart}
          title={copy.cart}
          type="button"
        >
          <CartIcon />
          <span>{copy.cart}</span>
        </button>
        <button
          aria-label={copy.invoices}
          onClick={onOpenInvoices}
          title={copy.invoices}
          type="button"
        >
          <SplitIcon />
          <span>{copy.invoices}</span>
        </button>
        <button
          aria-label={toolsLabel}
          onClick={() => onOpenTools('held')}
          title={toolsLabel}
          type="button"
        >
          <PauseIcon />
          <span>{toolsLabel}</span>
        </button>
        {productsEnabled && (
          <button
            aria-label={copy.barcode}
            onClick={() => onOpenTools('barcode')}
            title={copy.barcode}
            type="button"
          >
            <BarcodeIcon />
            <span>{copy.barcode}</span>
          </button>
        )}
      </nav>
    </aside>
  );
}

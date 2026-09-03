import type { RefObject } from 'react';
import type { PosLocale } from '../../core/locale';
import type { PosCatalogItem } from '../../core/types';
import type { PosOperationsCopy } from '../../shared/types/posOperations';

export function BarcodePanel({
  copy,
  inputRef,
  isScanning,
  locale,
  matches,
  onAddItem,
  onSubmit,
  onValueChange,
  value,
}: {
  copy: PosOperationsCopy;
  inputRef: RefObject<HTMLInputElement | null>;
  isScanning: boolean;
  locale: PosLocale;
  matches: PosCatalogItem[];
  onAddItem: (item: PosCatalogItem) => void;
  onSubmit: () => void;
  onValueChange: (value: string) => void;
  value: string;
}) {
  return (
    <section className="barcode-panel pos-tool-panel">
      <div className="pos-tool-heading">
        <div>
          <h3>{copy.scanTitle}</h3>
          <small>{copy.scanHint}</small>
        </div>
      </div>

      <form
        className="barcode-form"
        onSubmit={(event) => {
          event.preventDefault();
          onSubmit();
        }}
      >
        <input
          autoComplete="off"
          inputMode="numeric"
          onChange={(event) => onValueChange(event.target.value)}
          placeholder={copy.scanPlaceholder}
          ref={inputRef}
          value={value}
        />
        <button className="button-primary" disabled={isScanning || !value.trim()} type="submit">
          {isScanning ? copy.scanning : copy.scan}
        </button>
      </form>

      {matches.length > 0 && (
        <div className="barcode-match-list">
          {matches.map((item) => {
            const unavailable =
              item.type === 'PRODUCT' && item.trackStock && item.availableQuantity <= 0;
            return (
              <article key={`${item.type}-${item.id}`}>
                <div>
                  <strong>{localName(item, locale)}</strong>
                  <small>
                    {item.code} · {item.type}
                  </small>
                </div>
                <button
                  className="button-primary"
                  disabled={unavailable}
                  onClick={() => onAddItem(item)}
                  type="button"
                >
                  {unavailable ? copy.outOfStock : copy.scan}
                </button>
              </article>
            );
          })}
        </div>
      )}
    </section>
  );
}

function localName(item: PosCatalogItem, locale: PosLocale): string {
  if (locale === 'ar' && item.nameArabic.trim()) return item.nameArabic;
  return item.nameEnglish;
}

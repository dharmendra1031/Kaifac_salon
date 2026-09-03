import { usePosLocale } from '../../core/locale';
import type {
  PosCatalogItem,
  PosEmployeeSummary,
  PosItemType,
  PosSaleDraft,
  PosWorkspace,
} from '../../core/types';
import {
  BarcodeIcon,
  CalendarIcon,
  CatalogTypeIcon,
  ClockIcon,
  CustomerIcon,
  PackageIcon,
  PauseIcon,
  PlusIcon,
  SearchIcon,
  TagIcon,
} from '../../shared/components/PosIcons';
import type { PosCheckoutCopy as CheckoutCopy } from '../../shared/types/posCopy';
import { formatMoney } from '../../shared/utils/formatters';
import { itemTypeLabel } from '../../shared/utils/itemTypes';

export interface CatalogPanelProps {
  copy: CheckoutCopy;
  displayCatalog: PosCatalogItem[];
  draftLines: PosSaleDraft['lines'];
  employees: PosEmployeeSummary[];
  filteredCatalog: PosCatalogItem[];
  isOnline: boolean;
  isSearchingCatalog: boolean;
  lastAddedItemKey: string | null;
  onAddItem: (item: PosCatalogItem) => void;
  onAttachAppointment: () => void;
  onNewCustomer: () => void;
  onOpenTools: (tab: 'held' | 'barcode') => void;
  onRefresh: () => void;
  onSearchChange: (value: string) => void;
  onTypeFilterChange: (value: 'ALL' | PosItemType) => void;
  search: string;
  typeFilter: 'ALL' | PosItemType;
  workspace: PosWorkspace;
}

export function CatalogPanel({
  copy,
  displayCatalog,
  draftLines,
  employees,
  filteredCatalog,
  isOnline,
  isSearchingCatalog,
  lastAddedItemKey,
  onAddItem,
  onAttachAppointment,
  onNewCustomer,
  onOpenTools,
  onRefresh,
  onSearchChange,
  onTypeFilterChange,
  search,
  typeFilter,
  workspace,
}: CatalogPanelProps) {
  const { locale, t } = usePosLocale();
  const digits = workspace.branch.currencyDecimalDigits ?? 2;

  return (
    <section className="modern-pos-catalog enterprise-pos-catalog">
      <label className="figma-catalog-search">
        <SearchIcon />
        <input
          aria-label={copy.searchPlaceholder}
          onChange={(event) => onSearchChange(event.target.value)}
          placeholder={copy.searchPlaceholder}
          value={search}
        />
        <kbd>F2</kbd>
      </label>
      <nav className="modern-pos-tabs" aria-label={copy.catalog}>
        {(
          [
            ['ALL', copy.all],
            ['SERVICE', copy.service],
            ['PRODUCT', copy.product],
            ['MEMBERSHIP', copy.membership],
            ['PACKAGE', copy.package],
          ] as const
        ).map(([value, label]) => (
          <button
            aria-current={typeFilter === value ? 'page' : undefined}
            key={value}
            onClick={() => onTypeFilterChange(value)}
            type="button"
          >
            <span>{label}</span>
            <small>
              {value === 'ALL'
                ? displayCatalog.length
                : displayCatalog.filter((item) => item.type === value).length}
            </small>
          </button>
        ))}
        <span className="enterprise-result-count">
          {isSearchingCatalog ? '…' : filteredCatalog.length} {copy.items}
        </span>
        <button className="modern-pos-refresh" onClick={onRefresh} type="button">
          {copy.refresh}
        </button>
      </nav>

      <div className="modern-pos-catalog-grid enterprise-catalog-grid">
        {filteredCatalog.length === 0 ? (
          <div className="modern-pos-empty">
            <SearchIcon />
            <strong>{copy.noItems}</strong>
            <button
              onClick={() => {
                onSearchChange('');
                onTypeFilterChange('ALL');
              }}
              type="button"
            >
              {copy.clear}
            </button>
          </div>
        ) : (
          filteredCatalog.map((item) => {
            const stockMaximum =
              item.type === 'PRODUCT' && item.trackStock
                ? Math.max(Math.floor(item.availableQuantity), 0)
                : null;
            const unavailable = stockMaximum === 0;
            const cartLine = draftLines.find(
              (line) => line.id === item.id && line.type === item.type,
            );
            const itemKey = `${item.type}-${item.id}`;
            const itemName =
              locale === 'ar' && item.nameArabic.trim() ? item.nameArabic : item.nameEnglish;
            const atStockLimit = Boolean(
              stockMaximum != null && cartLine && cartLine.quantity >= stockMaximum,
            );
            const availableStaffCount =
              item.type === 'SERVICE'
                ? employees.filter(
                    (employee) =>
                      employee.isActive &&
                      employee.isBookable &&
                      (employee.skills.length === 0 ||
                        employee.skills.some(
                          (skill) =>
                            skill.isActive && skill.isBookable && skill.serviceId === item.id,
                        )),
                  ).length
                : 0;
            return (
              <article
                className={`modern-catalog-card enterprise-catalog-card modern-catalog-card-${item.type.toLowerCase()} ${cartLine ? 'is-in-cart' : ''} ${lastAddedItemKey === itemKey ? 'is-just-added' : ''}`}
                key={itemKey}
              >
                <div className="modern-catalog-card__visual">
                  <CatalogTypeIcon type={item.type} />
                </div>
                <div className="modern-catalog-card__body">
                  <small>{itemTypeLabel(item.type, copy)}</small>
                  <h3 title={itemName}>{itemName}</h3>
                  <p>{item.code}</p>
                  {item.type === 'PRODUCT' && item.trackStock && (
                    <em role={atStockLimit ? 'status' : undefined}>
                      {unavailable
                        ? t('outOfStock')
                        : atStockLimit
                          ? copy.stockLimitReached.replace('{quantity}', String(stockMaximum))
                          : t('available', { quantity: stockMaximum ?? item.availableQuantity })}
                    </em>
                  )}
                  <div className="enterprise-card-meta">
                    {item.durationMinutes != null && (
                      <span>
                        <ClockIcon />
                        {item.durationMinutes} {copy.minutes}
                      </span>
                    )}
                    {item.type === 'SERVICE' && availableStaffCount > 0 && (
                      <span>
                        <CustomerIcon />
                        {availableStaffCount} {copy.availableStaff}
                      </span>
                    )}
                    {item.validityDays != null && (
                      <span>
                        <CalendarIcon />
                        {item.validityDays} {copy.days}
                      </span>
                    )}
                    {item.discountPercentage != null && (
                      <span>
                        <TagIcon />
                        {item.discountPercentage}%
                      </span>
                    )}
                    {item.includedServiceCount != null && (
                      <span>
                        <PackageIcon />
                        {item.includedServiceCount} {copy.includedServices}
                      </span>
                    )}
                  </div>
                </div>
                {cartLine && (
                  <span
                    aria-label={`${cartLine.quantity} ${copy.itemInCart}`}
                    aria-live="polite"
                    className="enterprise-card-quantity"
                  >
                    {cartLine.quantity}
                  </span>
                )}
                <div className="enterprise-catalog-card__footer">
                  <strong>
                    {formatMoney(item.unitPrice, workspace.branch.currencyCode, digits)}
                  </strong>
                  <button
                    aria-label={`${copy.add}: ${itemName}`}
                    disabled={unavailable || atStockLimit}
                    onClick={() => onAddItem(item)}
                    title={
                      atStockLimit
                        ? copy.stockLimitReached.replace('{quantity}', String(stockMaximum))
                        : undefined
                    }
                    type="button"
                  >
                    <PlusIcon />
                    <span>
                      {lastAddedItemKey === itemKey
                        ? `${copy.added} · ${cartLine?.quantity ?? 1}`
                        : copy.add}
                    </span>
                  </button>
                </div>
              </article>
            );
          })
        )}
      </div>

      <section className="enterprise-quickbar" aria-label={copy.quickActions}>
        <div className={`enterprise-register-status ${isOnline ? 'is-online' : 'is-offline'}`}>
          <span />
          <strong>{isOnline ? copy.online : copy.offline}</strong>
          <small>{workspace.branch.todayLocalDate}</small>
        </div>
        <button onClick={onNewCustomer} type="button">
          <CustomerIcon />
          {copy.newCustomer}
        </button>
        <button onClick={onAttachAppointment} type="button">
          <CalendarIcon />
          {copy.attachAppointment}
        </button>
        <button onClick={() => onOpenTools('held')} type="button">
          <PauseIcon />
          {copy.holdBill}
        </button>
        <button onClick={() => onOpenTools('barcode')} type="button">
          <BarcodeIcon />
          {copy.barcode}
          <kbd>Ctrl B</kbd>
        </button>
      </section>
    </section>
  );
}

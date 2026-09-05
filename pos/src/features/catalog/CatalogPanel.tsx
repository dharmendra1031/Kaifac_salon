import { useState } from 'react';
import { usePosLocale } from '../../core/locale';
import type {
  PosCatalogItem,
  PosEmployeeSummary,
  PosItemType,
  PosSaleDraft,
  PosWorkspace,
} from '../../core/types';
import {
  CalendarIcon,
  CatalogTypeIcon,
  ClockIcon,
  CustomerIcon,
  PackageIcon,
  PlusIcon,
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
  onAddItem: (item: PosCatalogItem, employeeId?: number) => void;
  onAttachAppointment: () => void;
  onNewCustomer: () => void;
  onRefresh: () => void;
  onSearchChange: (value: string) => void;
  onTypeFilterChange: (value: 'ALL' | PosItemType) => void;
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
  onRefresh,
  onSearchChange,
  onTypeFilterChange,
  typeFilter,
  workspace,
}: CatalogPanelProps) {
  const { locale, t } = usePosLocale();
  const digits = workspace.branch.currencyDecimalDigits ?? 2;
  const hasConfiguredCatalog = displayCatalog.length > 0;
  const [pendingService, setPendingService] = useState<PosCatalogItem | null>(null);
  const [selectedEmployeeId, setSelectedEmployeeId] = useState('');

  const eligibleEmployees = pendingService
    ? employees.filter(
        (employee) =>
          employee.isActive &&
          employee.isBookable &&
          (employee.skills.length === 0 ||
            employee.skills.some(
              (skill) =>
                skill.isActive && skill.isBookable && skill.serviceId === pendingService.id,
            )),
      )
    : [];

  function requestAdd(item: PosCatalogItem) {
    if (item.type !== 'SERVICE') {
      onAddItem(item);
      return;
    }
    setPendingService(item);
    setSelectedEmployeeId('');
  }

  function closeEmployeePicker() {
    setPendingService(null);
    setSelectedEmployeeId('');
  }

  function confirmService() {
    const employeeId = Number(selectedEmployeeId);
    if (!pendingService || !Number.isSafeInteger(employeeId) || employeeId <= 0) return;
    onAddItem(pendingService, employeeId);
    closeEmployeePicker();
  }

  return (
    <section className="modern-pos-catalog enterprise-pos-catalog">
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
            <strong>
              {hasConfiguredCatalog ? copy.noItems : 'No sellable items are configured yet.'}
            </strong>
            {!hasConfiguredCatalog && (
              <p>
                Create and activate a service or product in the Admin portal, then refresh this POS
                catalog.
              </p>
            )}
            <button
              onClick={() => {
                if (hasConfiguredCatalog) {
                  onSearchChange('');
                  onTypeFilterChange('ALL');
                } else {
                  onRefresh();
                }
              }}
              type="button"
            >
              {hasConfiguredCatalog ? copy.clear : copy.refresh}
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
                    onClick={() => requestAdd(item)}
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
      </section>

      {pendingService && (
        <div
          aria-label="Assign employee"
          aria-modal="true"
          className="modern-payment-overlay"
          role="dialog"
        >
          <button
            aria-label={copy.close}
            className="modern-payment-backdrop"
            onClick={closeEmployeePicker}
            type="button"
          />
          <section className="modern-payment-modal service-employee-picker">
            <header>
              <div>
                <small>Service employee</small>
                <h2>Please select an employee for this service</h2>
              </div>
              <button aria-label={copy.close} onClick={closeEmployeePicker} type="button">
                ×
              </button>
            </header>
            <div className="modern-payment-body service-employee-picker__body">
              <strong>{pendingService.nameEnglish}</strong>
              <label htmlFor="service-employee-select">Employee</label>
              <select
                autoFocus
                id="service-employee-select"
                onChange={(event) => setSelectedEmployeeId(event.target.value)}
                required
                value={selectedEmployeeId}
              >
                <option value="">Please select an employee</option>
                {eligibleEmployees.map((employee) => (
                  <option key={employee.id} value={employee.id}>
                    {employee.code} ·{' '}
                    {locale === 'ar' && employee.nameArabic.trim()
                      ? employee.nameArabic
                      : employee.nameEnglish}
                  </option>
                ))}
              </select>
              {eligibleEmployees.length === 0 && (
                <p className="field-error">Please assign an employee for this service.</p>
              )}
            </div>
            <footer className="service-employee-picker__actions">
              <button onClick={closeEmployeePicker} type="button">
                Cancel
              </button>
              <button disabled={!selectedEmployeeId} onClick={confirmService} type="button">
                Assign and add
              </button>
            </footer>
          </section>
        </div>
      )}
    </section>
  );
}

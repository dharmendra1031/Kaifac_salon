import { useEffect, useMemo, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { PageHeader } from '../../shared/PageHeader';
import { InlineAlert } from '../../shared/ui';
import { BarcodeLabelsTab } from './BarcodeLabelsTab';
import { GoodsReceiptsTab } from './GoodsReceiptsTab';
import {
  getInventoryWorkspaceOptions,
  type InventoryWorkspaceBranchOption,
  type InventoryWorkspaceOptions,
} from './inventoryWorkspaceApi';
import { PurchaseOrdersTab } from './PurchaseOrdersTab';
import { StockTab } from './StockTab';
import { SuppliersTab } from './SuppliersTab';
import { TransfersTab } from './TransfersTab';
import './inventory.css';

type WorkspaceTab = 'stock' | 'suppliers' | 'orders' | 'receipts' | 'transfers' | 'labels';

const tabs: Array<{ id: WorkspaceTab; label: string; permissions: string[] }> = [
  { id: 'stock', label: 'Stock', permissions: ['inventory.view'] },
  { id: 'suppliers', label: 'Suppliers', permissions: ['purchase.view'] },
  { id: 'orders', label: 'Purchase orders', permissions: ['purchase.view'] },
  { id: 'receipts', label: 'Goods receipts', permissions: ['purchase.view'] },
  { id: 'transfers', label: 'Transfers', permissions: ['inventory.view'] },
  { id: 'labels', label: 'Barcode labels', permissions: ['products.view'] },
];

export function InventoryPurchasePage() {
  const { session } = useAuth();
  const { t } = useLocale();
  const token = session?.accessToken;
  const granted = useMemo(() => new Set(session?.user.permissions ?? []), [session]);
  const grantedTabs = useMemo(
    () => tabs.filter((tab) => tab.permissions.some((permission) => granted.has(permission))),
    [granted],
  );
  const [activeTab, setActiveTab] = useState<WorkspaceTab>(() => grantedTabs[0]?.id ?? 'stock');
  const [branchId, setBranchId] = useState(session?.user.defaultBranchId ?? '');
  const [options, setOptions] = useState<InventoryWorkspaceOptions | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [refreshKey, setRefreshKey] = useState(0);

  const branch = options?.branches.find((item) => item.id === branchId) ?? null;
  const visibleTabs = useMemo(
    () => branch
      ? grantedTabs.filter((tab) => isTabAllowedForBranch(tab.id, branch))
      : grantedTabs,
    [branch, grantedTabs],
  );

  useEffect(() => {
    if (!visibleTabs.some((tab) => tab.id === activeTab)) {
      setActiveTab(visibleTabs[0]?.id ?? 'stock');
    }
  }, [activeTab, visibleTabs]);

  useEffect(() => {
    if (!token) return;
    let mounted = true;
    setIsLoading(true);
    setError(null);
    getInventoryWorkspaceOptions(token, branchId || undefined)
      .then((result) => {
        if (!mounted) return;
        setOptions(result);
        if (!result.branches.some((item) => item.id === branchId)) {
          const nextBranch = result.branches.find((item) => item.id === session?.user.defaultBranchId)
            ?? result.branches[0];
          if (nextBranch) setBranchId(nextBranch.id);
        }
      })
      .catch((requestError: unknown) => {
        if (!mounted) return;
        setError(asApiError(requestError, t('Unable to load inventory workspace')));
      })
      .finally(() => mounted && setIsLoading(false));

    return () => {
      mounted = false;
    };
  }, [branchId, refreshKey, session?.user.defaultBranchId, t, token]);

  const refreshOptions = () => setRefreshKey((value) => value + 1);

  if (grantedTabs.length === 0) {
    return (
      <section className="dashboard-content inventory-page">
        <InlineAlert
          title={t('Access denied')}
          message={t('You do not have inventory, purchase or product permissions for this workspace.')}
        />
      </section>
    );
  }

  const selectedTabLabel = visibleTabs.find((tab) => tab.id === activeTab)?.label ?? 'Inventory';

  return (
    <section className="dashboard-content inventory-page">
      <PageHeader
        breadcrumbs={['Operations']}
        title={t('Inventory and purchasing')}
        subtitle={t('Manage stock, suppliers, purchase orders, receiving, transfers and barcode labels in one audited workspace.')}
        badge={t(selectedTabLabel)}
        secondaryActions={(
          <label className="inventory-branch-picker">
            <span>{t('Working branch')}</span>
            <select
              aria-label={t('Working branch')}
              value={branchId}
              onChange={(event) => setBranchId(event.target.value)}
            >
              {(options?.branches ?? []).map((item) => (
                <option key={item.id} value={item.id}>{item.code} · {item.name}</option>
              ))}
            </select>
          </label>
        )}
      />

      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {isLoading && <p className="inventory-loading">{t('Loading inventory workspace…')}</p>}
      {!isLoading && branch && visibleTabs.length === 0 && (
        <InlineAlert
          title={t('Access denied')}
          message={t('This branch does not allow any Inventory & Purchase workspace section for your active role.')}
        />
      )}

      {!isLoading && options && branch && visibleTabs.length > 0 && (
        <section className="resource-index inventory-resource-index">
          <div className="resource-index__tabs inventory-tabs" role="tablist" aria-label={t('Inventory workspace sections')}>
            {visibleTabs.map((tab) => (
              <button
                aria-selected={activeTab === tab.id}
                className={activeTab === tab.id ? 'is-active' : ''}
                key={tab.id}
                onClick={() => setActiveTab(tab.id)}
                role="tab"
                type="button"
              >
                {t(tab.label)}
              </button>
            ))}
          </div>

          <div className="inventory-resource-index__body">
            {activeTab === 'stock' && (
              <StockTab
                branch={branch}
                key={`stock-${branch.id}`}
                options={options}
                permissions={granted}
                token={token ?? ''}
                onStockChanged={refreshOptions}
              />
            )}
            {activeTab === 'suppliers' && (
              <SuppliersTab
                branch={branch}
                key={`suppliers-${branch.id}`}
                options={options}
                permissions={granted}
                token={token ?? ''}
                onSupplierChanged={refreshOptions}
              />
            )}
            {activeTab === 'orders' && (
              <PurchaseOrdersTab
                branch={branch}
                key={`orders-${branch.id}`}
                options={options}
                permissions={granted}
                token={token ?? ''}
                onOrderChanged={refreshOptions}
              />
            )}
            {activeTab === 'receipts' && (
              <GoodsReceiptsTab
                branch={branch}
                key={`receipts-${branch.id}`}
                options={options}
                permissions={granted}
                token={token ?? ''}
                onReceiptChanged={refreshOptions}
              />
            )}
            {activeTab === 'transfers' && (
              <TransfersTab
                branch={branch}
                key={`transfers-${branch.id}`}
                options={options}
                permissions={granted}
                token={token ?? ''}
                onTransferChanged={refreshOptions}
              />
            )}
            {activeTab === 'labels' && (
              <BarcodeLabelsTab
                branch={branch}
                key={`labels-${branch.id}`}
                options={options}
                token={token ?? ''}
              />
            )}
          </div>
        </section>
      )}
    </section>
  );
}

export interface InventoryTabProps {
  branch: InventoryWorkspaceBranchOption;
  options: InventoryWorkspaceOptions;
  permissions: ReadonlySet<string>;
  token: string;
}

function isTabAllowedForBranch(tab: WorkspaceTab, branch: InventoryWorkspaceBranchOption): boolean {
  if (tab === 'stock' || tab === 'transfers') return branch.canViewInventory;
  if (tab === 'suppliers' || tab === 'orders' || tab === 'receipts') return branch.canViewPurchases;
  return branch.canViewProducts;
}

export function asApiError(error: unknown, fallbackTitle: string): ApiError {
  return error instanceof ApiError ? error : new ApiError(0, fallbackTitle);
}

export function localDate(offsetDays = 0): string {
  const boundedOffset = Math.max(-3650, Math.min(3650, offsetDays));
  const date = new Date();
  date.setHours(12, 0, 0, 0);
  date.setDate(date.getDate() + boundedOffset);
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

export function requestKey(prefix: string): string {
  const value = typeof crypto !== 'undefined' && 'randomUUID' in crypto
    ? crypto.randomUUID()
    : `${Date.now()}-${Math.random().toString(36).slice(2)}`;
  return `${prefix}-${value}`;
}

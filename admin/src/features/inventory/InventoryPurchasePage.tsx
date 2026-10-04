import { useEffect, useMemo, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { randomKey } from '../../core/randomKey';
import { AdminPage, PageTabs } from '../../shared/AdminSystem';
import { InlineAlert, ActionButton, SelectInput } from '../../shared/ui';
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
  const currentBranchId = String(
    session?.user.currentBranchId ?? session?.user.defaultBranchId ?? '',
  );
  const [branchId, setBranchId] = useState<string>(currentBranchId);
  const [options, setOptions] = useState<InventoryWorkspaceOptions | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [refreshKey, setRefreshKey] = useState(0);

  const branch = options?.branches.find((item) => String(item.id) === branchId) ?? null;
  const visibleTabs = useMemo(
    () =>
      branch ? grantedTabs.filter((tab) => isTabAllowedForBranch(tab.id, branch)) : grantedTabs,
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
        if (!result.branches.some((item) => String(item.id) === branchId)) {
          const nextBranch =
            result.branches.find((item) => String(item.id) === currentBranchId) ??
            result.branches[0];
          if (nextBranch) setBranchId(String(nextBranch.id));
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
  }, [branchId, currentBranchId, refreshKey, t, token]);

  const refreshOptions = () => setRefreshKey((value) => value + 1);

  if (grantedTabs.length === 0) {
    return (
      <AdminPage
        title={t('Inventory and purchasing')}
        subtitle={t(
          'You do not have inventory, purchase or product permissions for this workspace.',
        )}
      >
        <InlineAlert
          title={t('Access denied')}
          message={t(
            'You do not have inventory, purchase or product permissions for this workspace.',
          )}
        />
      </AdminPage>
    );
  }

  const selectedTabLabel = visibleTabs.find((tab) => tab.id === activeTab)?.label ?? 'Inventory';

  return (
    <AdminPage
      badge={t(selectedTabLabel)}
      breadcrumbs={[t('Operations')]}
      className="inventory-page"
      secondaryActions={
        <label className="inventory-branch-picker">
          <span>{t('Working branch')}</span>
          <SelectInput
            aria-label={t('Working branch')}
            value={branchId}
            onChange={(event) => setBranchId(event.target.value)}
          >
            {(options?.branches ?? []).map((item) => (
              <option key={item.id} value={item.id}>
                {item.code} · {item.name}
              </option>
            ))}
          </SelectInput>
        </label>
      }
      subtitle={t(
        'Manage stock, suppliers, purchase orders, receiving, transfers and barcode labels in one audited workspace.',
      )}
      title={t('Inventory and purchasing')}
    >
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {isLoading && <p className="inventory-loading">{t('Loading inventory workspace…')}</p>}
      {!isLoading && branch && visibleTabs.length === 0 && (
        <InlineAlert
          title={t('Access denied')}
          message={t(
            'This branch does not allow any Inventory & Purchase workspace section for your active role.',
          )}
        />
      )}

      {!isLoading && options && branch && visibleTabs.length > 0 && (
        <>
          <PageTabs label={t('Inventory workspace sections')}>
            {visibleTabs.map((tab) => (
              <ActionButton
                aria-selected={activeTab === tab.id}
                className={activeTab === tab.id ? 'is-active' : ''}
                key={tab.id}
                onClick={() => setActiveTab(tab.id)}
                type="button"
              >
                {t(tab.label)}
              </ActionButton>
            ))}
          </PageTabs>

          <div className="inventory-workspace-body">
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
        </>
      )}
    </AdminPage>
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

export function shiftBusinessDate(date: string, offsetDays: number): string {
  const value = new Date(`${date}T00:00:00Z`);
  value.setUTCDate(value.getUTCDate() + offsetDays);
  return value.toISOString().slice(0, 10);
}

export function requestKey(prefix: string): string {
  return `${prefix}-${randomKey()}`;
}

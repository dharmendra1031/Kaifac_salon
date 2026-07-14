import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { ApiError } from '../../core/apiClient';
import { Button, Icon, InlineAlert, TextInput } from '../../shared/ui';
import { BranchServicePriceForm } from './BranchServicePriceForm';
import { ServicePackageForm } from './ServicePackageForm';
import {
  changeBranchServicePriceStatus,
  changeServicePackageStatus,
  getBranchServicePrices,
  getServicePackage,
  getServicePackageOptions,
  getServicePackages,
} from './servicePackagesApi';
import type {
  BranchServicePrice,
  BranchServicePriceListResponse,
  ServicePackage,
  ServicePackageFilters,
  ServicePackageListResponse,
  ServicePackageOptions,
} from './servicePackageTypes';

type PackageTab = 'packages' | 'prices';

const initialPackageFilters: ServicePackageFilters = {
  branchId: '',
  includeInactive: false,
  search: '',
};

export function ServicePackagesPage() {
  const { session } = useAuth();
  const [activeTab, setActiveTab] = useState<PackageTab>('packages');
  const [options, setOptions] = useState<ServicePackageOptions | null>(null);
  const [packageList, setPackageList] = useState<ServicePackageListResponse | null>(null);
  const [priceList, setPriceList] = useState<BranchServicePriceListResponse | null>(null);
  const [packageFilters, setPackageFilters] = useState(initialPackageFilters);
  const [searchInput, setSearchInput] = useState('');
  const [priceBranchId, setPriceBranchId] = useState('');
  const [priceIncludeInactive, setPriceIncludeInactive] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [isDetailLoading, setIsDetailLoading] = useState(false);
  const [isMutating, setIsMutating] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [packageEditor, setPackageEditor] = useState<ServicePackage | null | undefined>(undefined);
  const [priceEditor, setPriceEditor] = useState<BranchServicePrice | null | undefined>(undefined);
  const requestSequence = useRef(0);
  const detailSequence = useRef(0);

  const token = session?.accessToken;
  const permissions = session?.user.permissions ?? [];
  const canView = permissions.includes('services.view');
  const hasManagePermission = permissions.includes('services.manage');
  const canManagePackageMaster =
    hasManagePermission && options?.canManagePackageMaster === true;
  const canManagePrices =
    hasManagePermission && options?.branches.some((branch) => branch.canManage) === true;
  const canManage = activeTab === 'packages'
    ? canManagePackageMaster
    : canManagePrices;
  const isBusy = isLoading || isDetailLoading || isMutating;

  const activeServices = useMemo(
    () => options?.services.filter(
      (service) => service.isActive && service.isCategoryActive,
    ) ?? [],
    [options?.services],
  );
  const activeBranches = useMemo(
    () => options?.branches.filter((branch) => branch.isActive) ?? [],
    [options?.branches],
  );
  const manageableActiveBranches = useMemo(
    () => options?.branches.filter(
      (branch) => branch.isActive && branch.canManage,
    ) ?? [],
    [options?.branches],
  );

  const beginReload = useCallback(() => {
    requestSequence.current += 1;
    setIsLoading(true);
    setError(null);
    if (activeTab === 'packages') setPackageList(null);
    else setPriceList(null);
  }, [activeTab]);

  useEffect(() => {
    return () => {
      detailSequence.current += 1;
    };
  }, []);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setPackageFilters((current) => ({ ...current, search: searchInput.trim() }));
    }, 300);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  useEffect(() => {
    if (!token || !canView) {
      requestSequence.current += 1;
      setIsLoading(false);
      setOptions(null);
      setPackageList(null);
      setPriceList(null);
      return;
    }

    const requestId = ++requestSequence.current;
    let isMounted = true;
    setIsLoading(true);
    setError(null);

    const dataRequest = activeTab === 'packages'
      ? getServicePackages(token, packageFilters)
      : getBranchServicePrices(token, priceBranchId, priceIncludeInactive);

    Promise.all([getServicePackageOptions(token), dataRequest])
      .then(([optionResult, listResult]) => {
        if (!isMounted || requestSequence.current !== requestId) return;
        setOptions(optionResult);
        if (activeTab === 'packages') {
          setPackageList(listResult as ServicePackageListResponse);
          setPriceList(null);
        } else {
          setPriceList(listResult as BranchServicePriceListResponse);
          setPackageList(null);
        }
      })
      .catch((requestError: unknown) => {
        if (!isMounted || requestSequence.current !== requestId) return;
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, 'Unable to load service packages'),
        );
      })
      .finally(() => {
        if (isMounted && requestSequence.current === requestId) setIsLoading(false);
      });

    return () => {
      isMounted = false;
    };
  }, [activeTab, canView, packageFilters, priceBranchId, priceIncludeInactive, refreshKey, token]);

  if (!session) return null;

  if (!canView) {
    return (
      <div className="dashboard-content packages-page">
        <section className="panel permission-panel">
          <Icon name="shield" size={30} />
          <h1>Service package access is not available</h1>
          <p>Your role does not include the services.view permission.</p>
        </section>
      </div>
    );
  }

  function refresh() {
    beginReload();
    setRefreshKey((current) => current + 1);
  }

  function changeTab(next: PackageTab) {
    if (next === activeTab || isBusy) return;
    requestSequence.current += 1;
    setError(null);
    setIsLoading(true);
    setActiveTab(next);
  }

  function updatePackageFilters(change: Partial<ServicePackageFilters>) {
    beginReload();
    setPackageFilters((current) => ({ ...current, ...change }));
  }

  function canManageBranch(branchId: string): boolean {
    return options?.branches.some(
      (branch) => branch.id === branchId && branch.canManage,
    ) === true;
  }

  async function openPackageEditor(value: ServicePackage) {
    if (!token || isBusy || !canManagePackageMaster) return;
    const requestId = ++detailSequence.current;
    setIsDetailLoading(true);
    setError(null);
    try {
      const detail = await getServicePackage(token, value.id);
      if (detailSequence.current === requestId) setPackageEditor(detail);
    } catch (requestError) {
      if (detailSequence.current !== requestId) return;
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to load package details'),
      );
    } finally {
      if (detailSequence.current === requestId) setIsDetailLoading(false);
    }
  }

  async function handlePackageStatus(value: ServicePackage) {
    if (!token || isBusy || !canManagePackageMaster) return;
    const action = value.isActive ? 'deactivate' : 'activate';
    if (!window.confirm(`Are you sure you want to ${action} ${value.nameEnglish}?`)) return;

    setIsMutating(true);
    setError(null);
    try {
      await changeServicePackageStatus(token, value);
      refresh();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, `Unable to ${action} package`),
      );
    } finally {
      setIsMutating(false);
    }
  }

  async function handlePriceStatus(value: BranchServicePrice) {
    if (!token || isBusy || !canManageBranch(value.branchId)) return;
    const action = value.isActive ? 'deactivate' : 'activate';
    if (!window.confirm(`Are you sure you want to ${action} this branch price?`)) return;

    setIsMutating(true);
    setError(null);
    try {
      await changeBranchServicePriceStatus(token, value);
      refresh();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, `Unable to ${action} branch price`),
      );
    } finally {
      setIsMutating(false);
    }
  }

  const currency = activeTab === 'packages' ? packageList : priceList;
  const currencyCode = currency?.currencyCode ?? options?.currencyCode ?? 'KWD';
  const currencySymbol = currency?.currencySymbol ?? options?.currencySymbol ?? 'د.ك';
  const decimalDigits = currency?.currencyDecimalDigits ?? options?.currencyDecimalDigits ?? 3;
  const canCreateCurrentRecord = activeTab === 'packages'
    ? activeServices.length > 0 && activeBranches.length > 0
    : activeServices.length > 0 && manageableActiveBranches.length > 0;

  return (
    <div className="dashboard-content packages-page">
      <section className="packages-hero">
        <div>
          <span className="eyebrow">Services &amp; pricing</span>
          <h1>Packages &amp; Branch Prices</h1>
          <p>Create bilingual service bundles and controlled branch-specific service prices.</p>
        </div>
        {canManage && options && (
          <Button
            disabled={isBusy || !canCreateCurrentRecord}
            onClick={() => activeTab === 'packages'
              ? setPackageEditor(null)
              : setPriceEditor(null)}
          >
            {activeTab === 'packages' ? '+ Add package' : '+ Add branch price'}
          </Button>
        )}
      </section>

      {error && <InlineAlert title={error.title} message={error.message} />}

      {activeTab === 'packages' &&
        hasManagePermission &&
        options &&
        !options.canManagePackageMaster && (
          <InlineAlert
            message="Package master changes require a salon-scoped services role and access to every salon branch. You can still review authorized packages and manage prices for assigned branches."
            title="Branch-scoped package access"
            tone="info"
          />
        )}

      <div className="package-tabs" role="tablist" aria-label="Package management sections">
        <button
          aria-selected={activeTab === 'packages'}
          className={activeTab === 'packages' ? 'is-active' : ''}
          disabled={isMutating}
          onClick={() => changeTab('packages')}
          role="tab"
          type="button"
        >
          Service Packages
        </button>
        <button
          aria-selected={activeTab === 'prices'}
          className={activeTab === 'prices' ? 'is-active' : ''}
          disabled={isMutating}
          onClick={() => changeTab('prices')}
          role="tab"
          type="button"
        >
          Branch Service Prices
        </button>
      </div>

      {activeTab === 'packages' ? (
        <>
          <section className="panel package-toolbar" aria-label="Package filters">
            <TextInput
              aria-label="Search packages"
              disabled={isMutating}
              maxLength={100}
              onChange={(event) => {
                beginReload();
                setSearchInput(event.target.value);
              }}
              placeholder="Search code, English or Arabic name"
              value={searchInput}
            />
            <span className="select-shell">
              <select
                aria-label="Filter packages by branch"
                disabled={isMutating}
                onChange={(event) => updatePackageFilters({ branchId: event.target.value })}
                value={packageFilters.branchId}
              >
                <option value="">All authorized branches</option>
                {options?.branches.map((branch) => (
                  <option key={branch.id} value={branch.id}>
                    {branch.name}{branch.isActive ? '' : ' (Inactive)'}
                  </option>
                ))}
              </select>
            </span>
            <label className="inactive-filter">
              <input
                checked={packageFilters.includeInactive}
                disabled={isMutating}
                onChange={(event) => updatePackageFilters({ includeInactive: event.target.checked })}
                type="checkbox"
              />
              <span>Show inactive</span>
            </label>
            <span className="package-count">
              {isLoading ? 'Loading…' : `${packageList?.items.length ?? 0} packages`}
            </span>
          </section>

          <section className="package-card-grid">
            {isLoading ? (
              <div className="panel package-loading"><span className="loader-ring" /><p>Loading packages</p></div>
            ) : packageList?.items.length ? (
              packageList.items.map((value) => (
                <article className={`panel package-card ${value.isActive ? '' : 'is-inactive'}`} key={value.id}>
                  <header className="package-card__header">
                    <div>
                      <span className="package-code">{value.code}</span>
                      <h2>{value.nameEnglish}</h2>
                      <p dir="rtl">{value.nameArabic}</p>
                    </div>
                    <span className={`status-badge ${value.isOperational ? 'is-active' : ''}`}>
                      {value.isOperational ? 'Operational' : value.isActive ? 'Blocked' : 'Inactive'}
                    </span>
                  </header>

                  {!value.isOperational && value.operationalBlockReason && (
                    <div className="package-warning">
                      <Icon name="alert" size={17} />
                      <span>{value.operationalBlockReason}</span>
                    </div>
                  )}

                  <div className="package-metrics">
                    <span><small>Package price</small><strong>{formatMoney(value.price, currencySymbol, decimalDigits)}</strong></span>
                    <span><small>Validity</small><strong>{value.validityDays} days</strong></span>
                    <span><small>Services</small><strong>{value.items.length}</strong></span>
                    <span><small>Branches</small><strong>{value.branches.filter((branch) => branch.isActive).length}</strong></span>
                  </div>

                  <div className="package-service-chips">
                    {value.items.slice(0, 5).map((item) => (
                      <span className={item.isServiceActive ? '' : 'is-disabled'} key={item.id}>
                        {item.serviceNameEnglish} × {item.allowedQuantity}
                      </span>
                    ))}
                    {value.items.length > 5 && <span>+{value.items.length - 5} more</span>}
                  </div>

                  <div className="package-branch-summary">
                    {value.branches.map((branch) => (
                      <span className={branch.isActive && branch.isBranchActive ? 'is-active' : ''} key={branch.id}>
                        {branch.branchName}
                        {branch.overridePrice == null
                          ? ''
                          : ` · ${formatMoney(branch.overridePrice, currencySymbol, decimalDigits)}`}
                      </span>
                    ))}
                  </div>

                  {canManagePackageMaster && (
                    <footer className="row-actions package-card__actions">
                      <button disabled={isBusy} onClick={() => void openPackageEditor(value)} type="button">Edit</button>
                      <button disabled={isBusy} onClick={() => void handlePackageStatus(value)} type="button">
                        {value.isActive ? 'Deactivate' : 'Activate'}
                      </button>
                    </footer>
                  )}
                </article>
              ))
            ) : (
              <div className="panel empty-state package-empty-state">
                <Icon name="services" size={32} />
                <strong>No service packages found</strong>
                <p>Create the first package after active services and branches are available.</p>
              </div>
            )}
          </section>
        </>
      ) : (
        <>
          <section className="panel package-toolbar package-toolbar--prices" aria-label="Branch price filters">
            <span className="select-shell">
              <select
                aria-label="Filter prices by branch"
                disabled={isMutating}
                onChange={(event) => {
                  beginReload();
                  setPriceBranchId(event.target.value);
                }}
                value={priceBranchId}
              >
                <option value="">All authorized branches</option>
                {options?.branches.map((branch) => (
                  <option key={branch.id} value={branch.id}>
                    {branch.name}{branch.canManage ? '' : ' (Read only)'}
                  </option>
                ))}
              </select>
            </span>
            <label className="inactive-filter">
              <input
                checked={priceIncludeInactive}
                disabled={isMutating}
                onChange={(event) => {
                  beginReload();
                  setPriceIncludeInactive(event.target.checked);
                }}
                type="checkbox"
              />
              <span>Show inactive</span>
            </label>
            <span className="package-count">
              {isLoading ? 'Loading…' : `${priceList?.items.length ?? 0} price rules`}
            </span>
          </section>

          <section className="panel branch-price-panel">
            <header className="section-heading">
              <div><span className="eyebrow">Branch overrides</span><h2>Service price periods</h2></div>
              <span>{currencyCode}</span>
            </header>

            {isLoading ? (
              <div className="package-loading"><span className="loader-ring" /><p>Loading branch prices</p></div>
            ) : priceList?.items.length ? (
              <div className="branch-price-table" role="table" aria-label="Branch service prices">
                <div className="branch-price-table__header" role="row">
                  <span>Branch</span><span>Service</span><span>Default</span><span>Override</span><span>Period</span><span>Status</span><span>Actions</span>
                </div>
                {priceList.items.map((value) => {
                  const rowCanManage = canManageBranch(value.branchId);
                  return (
                    <article className={`branch-price-row ${value.isActive ? '' : 'is-inactive'}`} key={value.id} role="row">
                      <span role="cell"><strong>{value.branchName}</strong><small>{value.branchCode}</small></span>
                      <span role="cell"><strong>{value.serviceNameEnglish}</strong><small>{value.serviceCode}</small></span>
                      <span role="cell">{formatMoney(value.defaultPrice, currencySymbol, decimalDigits)}</span>
                      <span role="cell"><strong>{formatMoney(value.price, currencySymbol, decimalDigits)}</strong></span>
                      <span role="cell">{formatDate(value.effectiveFrom)} — {value.effectiveTo ? formatDate(value.effectiveTo) : 'Open'}</span>
                      <span role="cell"><span className={`status-badge ${value.isActive ? 'is-active' : ''}`}>{value.isActive ? 'Active' : 'Inactive'}</span></span>
                      <div className="row-actions" role="cell">
                        {rowCanManage && <>
                          <button disabled={isBusy} onClick={() => setPriceEditor(value)} type="button">Edit</button>
                          <button disabled={isBusy} onClick={() => void handlePriceStatus(value)} type="button">{value.isActive ? 'Deactivate' : 'Activate'}</button>
                        </>}
                      </div>
                    </article>
                  );
                })}
              </div>
            ) : (
              <div className="empty-state package-empty-state">
                <Icon name="branch" size={32} />
                <strong>No branch service prices</strong>
                <p>Salon default service prices remain in effect until an override is added.</p>
              </div>
            )}
          </section>
        </>
      )}

      {packageEditor !== undefined && token && options && canManagePackageMaster && (
        <ServicePackageForm
          key={packageEditor?.id ?? 'new-package'}
          onClose={() => setPackageEditor(undefined)}
          onSaved={() => {
            setPackageEditor(undefined);
            refresh();
          }}
          options={options}
          token={token}
          value={packageEditor}
        />
      )}

      {priceEditor !== undefined && token && options && canManagePrices && (
        <BranchServicePriceForm
          key={priceEditor?.id ?? 'new-price'}
          onClose={() => setPriceEditor(undefined)}
          onSaved={() => {
            setPriceEditor(undefined);
            refresh();
          }}
          options={options}
          token={token}
          value={priceEditor}
        />
      )}
    </div>
  );
}

function formatMoney(value: number, symbol: string, digits: number): string {
  return `${symbol} ${value.toFixed(digits)}`;
}

function formatDate(value: string): string {
  const date = new Date(`${value}T00:00:00`);
  return Number.isNaN(date.getTime())
    ? value
    : date.toLocaleDateString(undefined, { day: '2-digit', month: 'short', year: 'numeric' });
}

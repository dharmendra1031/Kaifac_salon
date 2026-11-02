import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useLocation, useNavigate } from 'react-router';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import {
  AdminPage,
  FilterBar,
  IndexCell,
  IndexRow,
  IndexTable,
  PageTabs,
  StatusBadge,
} from '../../shared/AdminSystem';
import {
  Icon,
  InlineAlert,
  TextInput,
  InputControl,
  ActionButton,
  SelectInput,
} from '../../shared/ui';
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
  const { t } = useLocale();
  const location = useLocation();
  const navigate = useNavigate();
  const selectedTab: PackageTab =
    location.pathname === '/branch-service-prices' ? 'prices' : 'packages';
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
  const canViewPackages = permissions.includes('packages.view');
  const canViewPrices = permissions.includes('services.view');
  const canView = canViewPackages || canViewPrices;
  // Permission changes must never leave the hidden packages tab active.
  const activeTab: PackageTab = !canViewPackages
    ? 'prices'
    : !canViewPrices
      ? 'packages'
      : selectedTab;
  const canManagePackageMaster =
    permissions.includes('packages.manage') && options?.canManagePackageMaster === true;
  const canManagePrices =
    permissions.includes('services.manage') &&
    options?.branches.some((branch) => branch.canManage) === true;
  const canManage = activeTab === 'packages' ? canManagePackageMaster : canManagePrices;
  const isBusy = isLoading || isDetailLoading || isMutating;

  const activeServices = useMemo(
    () => options?.services.filter((service) => service.isActive && service.isCategoryActive) ?? [],
    [options?.services],
  );
  const activeBranches = useMemo(
    () => options?.branches.filter((branch) => branch.isActive) ?? [],
    [options?.branches],
  );
  const manageableActiveBranches = useMemo(
    () => options?.branches.filter((branch) => branch.isActive && branch.canManage) ?? [],
    [options?.branches],
  );

  const beginReload = useCallback(() => {
    requestSequence.current += 1;
    setIsLoading(true);
    setError(null);
    if (activeTab === 'packages') setPackageList(null);
    else setPriceList(null);
  }, [activeTab]);

  useEffect(
    () => () => {
      detailSequence.current += 1;
    },
    [],
  );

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

    const dataRequest =
      activeTab === 'packages'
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
            : new ApiError(0, t('Unable to load service packages')),
        );
      })
      .finally(() => {
        if (isMounted && requestSequence.current === requestId) setIsLoading(false);
      });

    return () => {
      isMounted = false;
    };
  }, [
    activeTab,
    canView,
    packageFilters,
    priceBranchId,
    priceIncludeInactive,
    refreshKey,
    t,
    token,
  ]);

  if (!session) return null;

  if (!canView) {
    return (
      <AdminPage
        title={t('Packages & Branch Prices')}
        subtitle={t('Service package access is not available.')}
      >
        <section className="panel permission-panel">
          <Icon name="shield" size={30} />
          <h2>{t('Service package access is not available')}</h2>
          <p>{t('Your role does not include packages.view or services.view permission.')}</p>
        </section>
      </AdminPage>
    );
  }

  function refresh() {
    beginReload();
    setRefreshKey((current) => current + 1);
  }

  function changeTab(next: PackageTab) {
    if (next === activeTab || isBusy) return;
    if ((next === 'packages' && !canViewPackages) || (next === 'prices' && !canViewPrices)) return;
    setError(null);
    setIsLoading(true);
    navigate(next === 'prices' ? '/branch-service-prices' : '/service-packages');
  }

  function updatePackageFilters(change: Partial<ServicePackageFilters>) {
    beginReload();
    setPackageFilters((current) => ({ ...current, ...change }));
  }

  function canManageBranch(branchId: number): boolean {
    return options?.branches.some((branch) => branch.id === branchId && branch.canManage) === true;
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
          : new ApiError(0, t('Unable to load package details')),
      );
    } finally {
      if (detailSequence.current === requestId) setIsDetailLoading(false);
    }
  }

  async function handlePackageStatus(value: ServicePackage) {
    if (!token || isBusy || !canManagePackageMaster) return;
    const action = value.isActive ? t('deactivate') : t('activate');
    if (
      !window.confirm(
        t('Are you sure you want to {action} {name}?', { action, name: value.nameEnglish }),
      )
    )
      return;
    setIsMutating(true);
    setError(null);
    try {
      await changeServicePackageStatus(token, value);
      refresh();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to {action} package', { action })),
      );
    } finally {
      setIsMutating(false);
    }
  }

  async function handlePriceStatus(value: BranchServicePrice) {
    if (!token || isBusy || !canManageBranch(value.branchId)) return;
    const action = value.isActive ? t('deactivate') : t('activate');
    if (!window.confirm(t('Are you sure you want to {action} this branch price?', { action })))
      return;
    setIsMutating(true);
    setError(null);
    try {
      await changeBranchServicePriceStatus(token, value);
      refresh();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to {action} branch price', { action })),
      );
    } finally {
      setIsMutating(false);
    }
  }

  const currency = activeTab === 'packages' ? packageList : priceList;
  const currencySymbol = currency?.currencySymbol ?? options?.currencySymbol ?? 'د.ك';
  const decimalDigits = currency?.currencyDecimalDigits ?? options?.currencyDecimalDigits ?? 3;
  const canCreateCurrentRecord =
    activeTab === 'packages'
      ? activeServices.length > 0 && activeBranches.length > 0
      : activeServices.length > 0 && manageableActiveBranches.length > 0;
  const visibleCount =
    activeTab === 'packages' ? (packageList?.items.length ?? 0) : (priceList?.items.length ?? 0);

  return (
    <AdminPage
      badge={
        activeTab === 'packages'
          ? t('{count} packages', { count: visibleCount })
          : t('{count} price rules', { count: visibleCount })
      }
      breadcrumbs={[t('Services & pricing')]}
      className="packages-page"
      primaryAction={
        canManage && options ? (
          <ActionButton
            disabled={isBusy || !canCreateCurrentRecord}
            onClick={() =>
              activeTab === 'packages' ? setPackageEditor(null) : setPriceEditor(null)
            }
          >
            {activeTab === 'packages' ? t('Add package') : t('Add scheduled price')}
          </ActionButton>
        ) : undefined
      }
      subtitle={activeTab === 'packages'
        ? t('Create bilingual service bundles.')
        : t('Manage dated price rules for services. Set current branch prices in the Service form.')}
      title={activeTab === 'packages' ? t('Service Packages') : t('Advanced price schedules')}
    >
      {error && <InlineAlert title={error.title} message={error.message} />}
      {activeTab === 'packages' &&
        permissions.includes('packages.manage') &&
        options &&
        !options.canManagePackageMaster && (
          <InlineAlert
            message={t(
              'Package master changes require a salon-scoped services role and access to every salon branch. You can still review authorized packages and manage prices for assigned branches.',
            )}
            title={t('Branch-scoped package access')}
            tone="info"
          />
        )}

      <PageTabs label={t('Package management sections')}>
        {canViewPackages && <ActionButton
          aria-selected={activeTab === 'packages'}
          className={activeTab === 'packages' ? 'is-active' : ''}
          disabled={isMutating}
          onClick={() => changeTab('packages')}
          type="button"
        >
          {t('Service Packages')}
        </ActionButton>}
        {canViewPrices && activeTab === 'prices' && <ActionButton
          aria-selected={activeTab === 'prices'}
          className={activeTab === 'prices' ? 'is-active' : ''}
          disabled={isMutating}
          onClick={() => changeTab('prices')}
          type="button"
        >
          {t('Advanced price schedules')}
        </ActionButton>}
      </PageTabs>

      {activeTab === 'packages' ? (
        <>
          <FilterBar
            summary={
              isLoading
                ? t('Loading…')
                : t('{count} packages', { count: packageList?.items.length ?? 0 })
            }
          >
            <TextInput
              aria-label={t('Search packages')}
              disabled={isMutating}
              maxLength={100}
              onChange={(event) => {
                beginReload();
                setSearchInput(event.target.value);
              }}
              placeholder={t('Search code, English or Arabic name')}
              value={searchInput}
            />
            <SelectInput
              aria-label={t('Filter packages by branch')}
              disabled={isMutating}
              onChange={(event) => updatePackageFilters({ branchId: event.target.value })}
              value={packageFilters.branchId}
            >
              <option value="">{t('All authorized branches')}</option>
              {options?.branches.map((branch) => (
                <option key={branch.id} value={branch.id}>
                  {branch.name}
                  {branch.isActive ? '' : ` (${t('Inactive')})`}
                </option>
              ))}
            </SelectInput>
            <label className="inventory-check">
              <InputControl
                checked={packageFilters.includeInactive}
                disabled={isMutating}
                onChange={(event) =>
                  updatePackageFilters({ includeInactive: event.target.checked })
                }
                type="checkbox"
              />
              {t('Show inactive')}
            </label>
          </FilterBar>

          <IndexTable
            ariaLabel={t('Service packages')}
            columns="minmax(240px, 1.35fr) 130px 100px 100px 100px 110px minmax(150px, auto)"
            empty={isLoading ? t('Loading packages') : t('No service packages found.')}
            headers={[
              t('Package'),
              t('Price'),
              t('Validity'),
              t('Services'),
              t('Branches'),
              t('Status'),
              t('Actions'),
            ]}
          >
            {packageList?.items.map((value) => (
              <IndexRow className={!value.isActive ? 'is-muted' : ''} key={value.id}>
                <IndexCell>
                  <strong>{value.nameEnglish}</strong>
                  <small>{value.code}</small>
                  <small dir="rtl">{value.nameArabic}</small>
                  {!value.isOperational && value.operationalBlockReason && (
                    <small>{value.operationalBlockReason}</small>
                  )}
                </IndexCell>
                <IndexCell className="is-numeric">
                  {formatMoney(value.price, currencySymbol, decimalDigits)}
                </IndexCell>
                <IndexCell className="is-numeric">
                  {value.validityDays} {t('days')}
                </IndexCell>
                <IndexCell className="is-numeric">{value.items.length}</IndexCell>
                <IndexCell className="is-numeric">
                  {value.branches.filter((branch) => branch.isActive).length}
                </IndexCell>
                <IndexCell>
                  <StatusBadge
                    tone={value.isOperational ? 'success' : value.isActive ? 'warning' : 'neutral'}
                  >
                    {value.isOperational
                      ? t('Operational')
                      : value.isActive
                        ? t('Blocked')
                        : t('Inactive')}
                  </StatusBadge>
                </IndexCell>
                <IndexCell className="resource-index__actions">
                  {canManagePackageMaster && (
                    <>
                      <ActionButton
                        disabled={isBusy}
                        onClick={() => void openPackageEditor(value)}
                        type="button"
                      >
                        {t('Edit')}
                      </ActionButton>
                      <ActionButton
                        disabled={isBusy}
                        onClick={() => void handlePackageStatus(value)}
                        type="button"
                      >
                        {value.isActive ? t('Deactivate') : t('Activate')}
                      </ActionButton>
                    </>
                  )}
                </IndexCell>
              </IndexRow>
            ))}
          </IndexTable>
        </>
      ) : (
        <>
          <FilterBar
            summary={
              isLoading
                ? t('Loading…')
                : t('{count} price rules', { count: priceList?.items.length ?? 0 })
            }
          >
            <SelectInput
              aria-label={t('Filter prices by branch')}
              disabled={isMutating}
              onChange={(event) => {
                beginReload();
                setPriceBranchId(event.target.value);
              }}
              value={priceBranchId}
            >
              <option value="">{t('All authorized branches')}</option>
              {options?.branches.map((branch) => (
                <option key={branch.id} value={branch.id}>
                  {branch.name}
                  {branch.canManage ? '' : ` (${t('Read only')})`}
                </option>
              ))}
            </SelectInput>
            <label className="inventory-check">
              <InputControl
                checked={priceIncludeInactive}
                disabled={isMutating}
                onChange={(event) => {
                  beginReload();
                  setPriceIncludeInactive(event.target.checked);
                }}
                type="checkbox"
              />
              {t('Show inactive')}
            </label>
          </FilterBar>

          <IndexTable
            ariaLabel={t('Branch service prices')}
            columns="minmax(170px, .9fr) minmax(210px, 1.1fr) 120px 120px 190px 90px minmax(150px, auto)"
            empty={isLoading ? t('Loading branch prices') : t('No branch service prices.')}
            headers={[
              t('Branch'),
              t('Service'),
              t('Default'),
              t('Override'),
              t('Period'),
              t('Status'),
              t('Actions'),
            ]}
          >
            {priceList?.items.map((value) => {
              const rowCanManage = canManageBranch(value.branchId);
              return (
                <IndexRow className={!value.isActive ? 'is-muted' : ''} key={value.id}>
                  <IndexCell>
                    <strong>{value.branchName}</strong>
                    <small>{value.branchCode}</small>
                  </IndexCell>
                  <IndexCell>
                    <strong>{value.serviceNameEnglish}</strong>
                    <small>{value.serviceCode}</small>
                  </IndexCell>
                  <IndexCell className="is-numeric">
                    {formatMoney(value.defaultPrice, currencySymbol, decimalDigits)}
                  </IndexCell>
                  <IndexCell className="is-numeric">
                    <strong>{formatMoney(value.price, currencySymbol, decimalDigits)}</strong>
                  </IndexCell>
                  <IndexCell>
                    {formatDate(value.effectiveFrom)} —{' '}
                    {value.effectiveTo ? formatDate(value.effectiveTo) : t('Open')}
                  </IndexCell>
                  <IndexCell>
                    <StatusBadge tone={value.isActive ? 'success' : 'neutral'}>
                      {value.isActive ? t('Active') : t('Inactive')}
                    </StatusBadge>
                  </IndexCell>
                  <IndexCell className="resource-index__actions">
                    {rowCanManage && (
                      <>
                        <ActionButton
                          disabled={isBusy}
                          onClick={() => setPriceEditor(value)}
                          type="button"
                        >
                          {t('Edit')}
                        </ActionButton>
                        <ActionButton
                          disabled={isBusy}
                          onClick={() => void handlePriceStatus(value)}
                          type="button"
                        >
                          {value.isActive ? t('Deactivate') : t('Activate')}
                        </ActionButton>
                      </>
                    )}
                  </IndexCell>
                </IndexRow>
              );
            })}
          </IndexTable>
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
    </AdminPage>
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

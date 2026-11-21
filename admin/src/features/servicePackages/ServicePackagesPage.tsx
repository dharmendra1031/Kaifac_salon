import { useEffect, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { AdminPage, FilterBar, IndexCell, IndexRow, IndexTable, StatusBadge } from '../../shared/AdminSystem';
import { ActionButton, Icon, InlineAlert, InputControl, SelectInput, TextInput } from '../../shared/ui';
import { ServicePackageForm } from './ServicePackageForm';
import {
  changeServicePackageStatus,
  getServicePackage,
  getServicePackageOptions,
  getServicePackages,
} from './servicePackagesApi';
import type {
  ServicePackage,
  ServicePackageFilters,
  ServicePackageListResponse,
  ServicePackageOptions,
} from './servicePackageTypes';

const initialFilters: ServicePackageFilters = { branchId: '', includeInactive: false, search: '' };

export function ServicePackagesPage() {
  const { session } = useAuth();
  const { t } = useLocale();
  const [options, setOptions] = useState<ServicePackageOptions | null>(null);
  const [list, setList] = useState<ServicePackageListResponse | null>(null);
  const [filters, setFilters] = useState(initialFilters);
  const [searchInput, setSearchInput] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [isDetailLoading, setIsDetailLoading] = useState(false);
  const [isMutating, setIsMutating] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [editor, setEditor] = useState<ServicePackage | null | undefined>(undefined);
  const requestSequence = useRef(0);
  const detailSequence = useRef(0);

  const token = session?.accessToken;
  const permissions = session?.user.permissions ?? [];
  const canView = permissions.includes('packages.view');
  const canManage = permissions.includes('packages.manage') && options?.canManagePackageMaster === true;
  const isBusy = isLoading || isDetailLoading || isMutating;
  const hasActiveService = options?.services.some((service) => service.isActive && service.isCategoryActive) === true;
  const hasActiveBranch = options?.branches.some((branch) => branch.isActive) === true;

  useEffect(() => () => { detailSequence.current += 1; }, []);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setFilters((current) => ({ ...current, search: searchInput.trim() }));
    }, 300);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  useEffect(() => {
    if (!token || !canView) {
      requestSequence.current += 1;
      setIsLoading(false);
      setOptions(null);
      setList(null);
      return;
    }

    const requestId = ++requestSequence.current;
    let isMounted = true;
    setIsLoading(true);
    setError(null);
    Promise.all([getServicePackageOptions(token), getServicePackages(token, filters)])
      .then(([optionResult, listResult]) => {
        if (!isMounted || requestSequence.current !== requestId) return;
        setOptions(optionResult);
        setList(listResult);
      })
      .catch((requestError: unknown) => {
        if (!isMounted || requestSequence.current !== requestId) return;
        setError(requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to load service packages')));
      })
      .finally(() => {
        if (isMounted && requestSequence.current === requestId) setIsLoading(false);
      });
    return () => { isMounted = false; };
  }, [canView, filters, refreshKey, t, token]);

  if (!session) return null;

  if (!canView) {
    return (
      <AdminPage title={t('Service Packages')} subtitle={t('Service package access is not available.')}>
        <section className="panel permission-panel">
          <Icon name="shield" size={30} />
          <h2>{t('Service package access is not available')}</h2>
          <p>{t('Your role does not include packages.view permission.')}</p>
        </section>
      </AdminPage>
    );
  }

  function refresh() {
    requestSequence.current += 1;
    setIsLoading(true);
    setError(null);
    setList(null);
    setRefreshKey((current) => current + 1);
  }

  function updateFilters(change: Partial<ServicePackageFilters>) {
    requestSequence.current += 1;
    setIsLoading(true);
    setError(null);
    setList(null);
    setFilters((current) => ({ ...current, ...change }));
  }

  async function openEditor(value: ServicePackage) {
    if (!token || isBusy || !canManage) return;
    const requestId = ++detailSequence.current;
    setIsDetailLoading(true);
    setError(null);
    try {
      const detail = await getServicePackage(token, value.id);
      if (detailSequence.current === requestId) setEditor(detail);
    } catch (requestError) {
      if (detailSequence.current !== requestId) return;
      setError(requestError instanceof ApiError
        ? requestError
        : new ApiError(0, t('Unable to load package details')));
    } finally {
      if (detailSequence.current === requestId) setIsDetailLoading(false);
    }
  }

  async function handleStatus(value: ServicePackage) {
    if (!token || isBusy || !canManage) return;
    const action = value.isActive ? t('deactivate') : t('activate');
    if (!window.confirm(t('Are you sure you want to {action} {name}?', {
      action, name: value.nameEnglish,
    }))) return;
    setIsMutating(true);
    setError(null);
    try {
      await changeServicePackageStatus(token, value);
      refresh();
    } catch (requestError) {
      setError(requestError instanceof ApiError
        ? requestError
        : new ApiError(0, t('Unable to {action} package', { action })));
    } finally {
      setIsMutating(false);
    }
  }

  const currencySymbol = list?.currencySymbol ?? options?.currencySymbol ?? '';
  const decimalDigits = list?.currencyDecimalDigits ?? options?.currencyDecimalDigits ?? 3;

  return (
    <AdminPage
      badge={t('{count} packages', { count: list?.items.length ?? 0 })}
      breadcrumbs={[t('Services & pricing')]}
      className="packages-page"
      primaryAction={canManage && options ? (
        <ActionButton disabled={isBusy || !hasActiveService || !hasActiveBranch}
          onClick={() => setEditor(null)}>
          {t('Add package')}
        </ActionButton>
      ) : undefined}
      subtitle={t('Create bilingual service bundles.')}
      title={t('Service Packages')}
    >
      {error && <InlineAlert title={error.title} message={error.message} />}
      {permissions.includes('packages.manage') && options && !options.canManagePackageMaster && (
        <InlineAlert
          message={t('Package master changes require a salon-scoped services role and access to every salon branch.')}
          title={t('Branch-scoped package access')}
          tone="info"
        />
      )}

      <FilterBar summary={isLoading ? t('Loading…') : t('{count} packages', { count: list?.items.length ?? 0 })}>
        <TextInput
          aria-label={t('Search packages')}
          disabled={isMutating}
          maxLength={100}
          onChange={(event) => {
            requestSequence.current += 1;
            setIsLoading(true);
            setList(null);
            setSearchInput(event.target.value);
          }}
          placeholder={t('Search code, English or Arabic name')}
          value={searchInput}
        />
        <SelectInput
          aria-label={t('Filter packages by branch')}
          disabled={isMutating}
          onChange={(event) => updateFilters({ branchId: event.target.value })}
          value={filters.branchId}
        >
          <option value="">{t('All authorized branches')}</option>
          {options?.branches.map((branch) => (
            <option key={branch.id} value={branch.id}>
              {branch.name}{branch.isActive ? '' : ` (${t('Inactive')})`}
            </option>
          ))}
        </SelectInput>
        <label className="inventory-check">
          <InputControl
            checked={filters.includeInactive}
            disabled={isMutating}
            onChange={(event) => updateFilters({ includeInactive: event.target.checked })}
            type="checkbox"
          />
          {t('Show inactive')}
        </label>
      </FilterBar>

      <IndexTable
        ariaLabel={t('Service packages')}
        columns="minmax(240px, 1.35fr) 130px 100px 100px 100px 110px minmax(150px, auto)"
        empty={isLoading ? t('Loading packages') : t('No service packages found.')}
        headers={[t('Package'), t('Price'), t('Validity'), t('Services'), t('Branches'), t('Status'), t('Actions')]}
      >
        {list?.items.map((value) => (
          <IndexRow className={!value.isActive ? 'is-muted' : ''} key={value.id}>
            <IndexCell>
              <strong>{value.nameEnglish}</strong>
              <small>{value.code}</small>
              <small dir="rtl">{value.nameArabic}</small>
              {!value.isOperational && value.operationalBlockReason && (
                <small>{value.operationalBlockReason}</small>
              )}
            </IndexCell>
            <IndexCell className="is-numeric">{currencySymbol} {value.price.toFixed(decimalDigits)}</IndexCell>
            <IndexCell className="is-numeric">{value.validityDays} {t('days')}</IndexCell>
            <IndexCell className="is-numeric">{value.items.length}</IndexCell>
            <IndexCell className="is-numeric">{value.branches.filter((branch) => branch.isActive).length}</IndexCell>
            <IndexCell>
              <StatusBadge tone={value.isOperational ? 'success' : value.isActive ? 'warning' : 'neutral'}>
                {value.isOperational ? t('Operational') : value.isActive ? t('Blocked') : t('Inactive')}
              </StatusBadge>
            </IndexCell>
            <IndexCell className="resource-index__actions">
              {canManage && (
                <>
                  <ActionButton disabled={isBusy} onClick={() => void openEditor(value)} type="button">
                    {t('Edit')}
                  </ActionButton>
                  <ActionButton disabled={isBusy} onClick={() => void handleStatus(value)} type="button">
                    {value.isActive ? t('Deactivate') : t('Activate')}
                  </ActionButton>
                </>
              )}
            </IndexCell>
          </IndexRow>
        ))}
      </IndexTable>

      {editor !== undefined && token && options && canManage && (
        <ServicePackageForm
          key={editor?.id ?? 'new-package'}
          onClose={() => setEditor(undefined)}
          onSaved={() => { setEditor(undefined); refresh(); }}
          options={options}
          token={token}
          value={editor}
        />
      )}
    </AdminPage>
  );
}

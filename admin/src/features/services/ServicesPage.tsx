import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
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
} from '../../shared/AdminSystem';
import { ActionButton, Icon, InlineAlert, SelectInput, TextInput } from '../../shared/ui';
import { ServiceCategoryForm } from './ServiceCategoryForm';
import { ServiceForm } from './ServiceForm';
import { BranchServicePriceEditor } from './BranchServicePriceEditor';
import {
  changeSalonServiceStatus,
  changeServiceCategoryStatus,
  getServiceCategories,
  getServices,
} from './servicesApi';
import type {
  SalonService,
  ServiceCategory,
  ServiceFilters,
  ServiceListResponse,
} from './serviceTypes';

const maximumSearchLength = 100;

const initialFilters: ServiceFilters = {
  branchId: '',
  categoryId: '',
  includeInactive: false,
  search: '',
  page: 1,
  pageSize: 20,
};

export function ServicesPage() {
  const { session } = useAuth();
  const { t } = useLocale();
  const [categories, setCategories] = useState<ServiceCategory[]>([]);
  const [catalog, setCatalog] = useState<ServiceListResponse | null>(null);
  const [allServices, setAllServices] = useState<SalonService[]>([]);
  const [filters, setFilters] = useState<ServiceFilters>(initialFilters);
  const [searchInput, setSearchInput] = useState('');
  const [showCategories, setShowCategories] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [isMutating, setIsMutating] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [categoryEditor, setCategoryEditor] = useState<ServiceCategory | null | undefined>(
    undefined,
  );
  const [serviceEditor, setServiceEditor] = useState<SalonService | null | undefined>(undefined);
  const [branchPriceEditor, setBranchPriceEditor] = useState<SalonService | null>(null);
  const requestSequence = useRef(0);

  const token = session?.accessToken;
  const permissions = session?.user.permissions ?? [];
  const canView = permissions.includes('services.view');
  const canManage = permissions.includes('services.manage');
  const canManageMaster = canManage && catalog?.canManageServiceMaster === true;
  const isBusy = isLoading || isMutating;

  const activeCategories = useMemo(
    () => categories.filter((category) => category.isActive),
    [categories],
  );
  const visibleCategories = useMemo(
    () => (filters.includeInactive ? categories : activeCategories),
    [activeCategories, categories, filters.includeInactive],
  );
  const categoriesById = useMemo(
    () => new Map(categories.map((category) => [category.id, category])),
    [categories],
  );

  const nextCategoryCode = useMemo(() => {
    const highestCode = categories.reduce((highest, category) => {
      const numericCode = Number.parseInt(category.code, 10);

      if (!Number.isFinite(numericCode)) {
        return highest;
      }

      return Math.max(highest, numericCode);
    }, 0);

    return String(highestCode + 1);
  }, [categories]);

  const beginReload = useCallback(() => {
    requestSequence.current += 1;
    setIsLoading(true);
    setCatalog(null);
  }, []);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setFilters((current) => ({ ...current, search: searchInput.trim(), page: 1 }));
    }, 300);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  useEffect(() => {
    if (filters.includeInactive || !filters.categoryId || categories.length === 0) return;
    const selectedCategory = categoriesById.get(Number(filters.categoryId));
    if (selectedCategory && !selectedCategory.isActive) {
      beginReload();
      setFilters((current) => ({ ...current, categoryId: '', page: 1 }));
    }
  }, [beginReload, categories.length, categoriesById, filters.categoryId, filters.includeInactive]);

  useEffect(() => {
    if (!token || !canView) {
      requestSequence.current += 1;
      setIsLoading(false);
      setCategories([]);
      setCatalog(null);
      return;
    }

    const requestId = ++requestSequence.current;
    let isMounted = true;
    setIsLoading(true);
    setError(null);
    setCatalog(null);

    Promise.all([getServiceCategories(token, true), getServices(token, filters)])
      .then(([categoryResult, serviceResult]) => {
        if (!isMounted || requestSequence.current !== requestId) return;
        setCategories(categoryResult);
        setCatalog(serviceResult);
        setAllServices(serviceResult.items);
      })
      .catch((requestError: unknown) => {
        if (!isMounted || requestSequence.current !== requestId) return;
        setCategories([]);
        setCatalog(null);
        setAllServices([]);
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, t('Unable to load services')),
        );
      })
      .finally(() => {
        if (isMounted && requestSequence.current === requestId) setIsLoading(false);
      });

    return () => {
      isMounted = false;
    };
  }, [canView, filters, refreshKey, t, token]);

  useEffect(() => {
    if (!catalog || isLoading) return;
    const lastPage = Math.max(1, Math.ceil(catalog.totalCount / catalog.pageSize));
    if (filters.page > lastPage) {
      setFilters((current) => ({ ...current, page: lastPage }));
    }
  }, [catalog, filters.page, isLoading]);

  if (!session) return null;

  if (!canView) {
    return (
      <AdminPage title={t('Services')} subtitle={t('Services access is not available.')}>
        <section className="panel permission-panel">
          <Icon name="shield" size={30} />
          <h2>{t('Services access is not available')}</h2>
          <p>{t('Your role does not include the services.view permission.')}</p>
        </section>
      </AdminPage>
    );
  }

  function refresh() {
    beginReload();
    setRefreshKey((current) => current + 1);
  }

  function handleSearchInputChange(value: string) {
    setSearchInput(value);
  }

  function changeFilters(change: Partial<ServiceFilters>) {
    beginReload();
    setFilters((current) => ({ ...current, ...change, page: 1 }));
  }

  function openServiceEditor(service: SalonService) {
    if (isBusy || activeCategories.length === 0 || (catalog?.branches.length ?? 0) === 0) return;
    setError(null);
    setServiceEditor(service);
  }

  async function handleCategoryStatus(category: ServiceCategory) {
    if (!token || isBusy) return;
    const action = category.isActive ? t('deactivate') : t('activate');
    if (
      !window.confirm(
        t('Are you sure you want to {action} {name}?', { action, name: category.nameEnglish }),
      )
    )
      return;

    setIsMutating(true);
    setError(null);
    try {
      await changeServiceCategoryStatus(token, category);
      refresh();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to {action} category', { action })),
      );
    } finally {
      setIsMutating(false);
    }
  }

  async function handleServiceStatus(service: SalonService) {
    if (!token || isBusy) return;
    const category = categoriesById.get(service.categoryId);
    if (!service.isActive && !category?.isActive) {
      setError(
        new ApiError(
          409,
          t('Category is inactive'),
          t('Activate this service category before activating the service.'),
        ),
      );
      return;
    }

    const action = service.isActive ? t('deactivate') : t('activate');
    if (
      !window.confirm(
        t('Are you sure you want to {action} {name}?', { action, name: service.nameEnglish }),
      )
    )
      return;

    setIsMutating(true);
    setError(null);
    try {
      await changeSalonServiceStatus(token, service);
      refresh();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to {action} service', { action })),
      );
    } finally {
      setIsMutating(false);
    }
  }

  const serviceCount = catalog?.totalCount ?? 0;
  const pageCount = Math.max(1, Math.ceil(serviceCount / filters.pageSize));
  const currentPage = catalog?.page ?? filters.page;
  const firstRecord = serviceCount ? (currentPage - 1) * filters.pageSize + 1 : 0;
  const lastRecord = Math.min(currentPage * filters.pageSize, serviceCount);
  const currencyCode = catalog?.currencyCode ?? 'KWD';
  const currencySymbol = catalog?.currencySymbol ?? 'د.ك';
  const currencyDecimalDigits = catalog?.currencyDecimalDigits ?? 3;
  const serviceBranches = catalog?.branches ?? [];
  const branch = serviceBranches.find((item) => item.id === session.user.currentBranchId);
  const isBranchView = catalog?.canViewAllBranches === false;
  const canEditCurrentBranchPrice = canManage && !canManageMaster && branch?.canManage === true;
  const branchNamesById = new Map(serviceBranches.map((branch) => [branch.id, branch.name]));
  const viewedBranchId = filters.branchId
    ? Number(filters.branchId)
    : isBranchView ? branch?.id : undefined;

  return (
    <AdminPage
      badge={
        serviceCount === 1
          ? t('{count} service', { count: serviceCount })
          : t('{count} services', { count: serviceCount })
      }
      breadcrumbs={[t('Catalog')]}
      className="services-page"
      primaryAction={
        canManageMaster ? (
          <ActionButton
            disabled={
              isBusy || !catalog || activeCategories.length === 0 || serviceBranches.length === 0
            }
            onClick={() => setServiceEditor(null)}
          >
            {t('Add service')}
          </ActionButton>
        ) : undefined
      }
      secondaryActions={
        canManageMaster ? (
          <ActionButton
            onClick={() => setShowCategories((current) => !current)}
            variant="secondary"
            type="button"
          >
            {showCategories ? t('View services') : t('Manage categories')}
          </ActionButton>
        ) : undefined
      }
      subtitle={
        canManageMaster
          ? t('Manage service categories, duration, bilingual names, pricing and branch availability.')
          : canEditCurrentBranchPrice
            ? t('View your branch services and edit only your branch prices.')
            : t('View available salon services.')
      }
      title={t('Services')}
    >
      {error && <InlineAlert title={error.title} message={error.message} />}
      {catalog && serviceBranches.length === 0 && canManageMaster && (
        <InlineAlert
          title={t('No active branch available')}
          message={t('Create or activate a branch before creating services.')}
          tone="info"
        />
      )}

      <PageTabs label={t('Service views')}>
        <ActionButton
          aria-selected={!filters.includeInactive}
          className={!filters.includeInactive ? 'is-active' : ''}
          onClick={() => changeFilters({ includeInactive: false })}
          type="button"
        >
          {t('Active')}
        </ActionButton>
        <ActionButton
          aria-selected={filters.includeInactive}
          className={filters.includeInactive ? 'is-active' : ''}
          onClick={() => changeFilters({ includeInactive: true })}
          type="button"
        >
          {t('All')}
        </ActionButton>
      </PageTabs>

      {!showCategories && (
        <FilterBar>
          <TextInput
            aria-label={t('Search services')}
            disabled={isMutating}
            maxLength={maximumSearchLength}
            onChange={(event) => handleSearchInputChange(event.target.value)}
            placeholder={t('Search code, English or Arabic name')}
            value={searchInput}
          />

          <label className="services-branch-filter">
            {t('Viewing branch')}
            <SelectInput
              aria-label={t('Viewing branch')}
              disabled={isMutating || serviceBranches.length === 0}
              onChange={(event) => changeFilters({ branchId: event.target.value })}
              value={
                filters.branchId ||
                (catalog?.canViewAllBranches ? '' : String(session.user.currentBranchId))
              }
            >
              {catalog?.canViewAllBranches && (
                <option value="">{t('All branches')}</option>
              )}
              {serviceBranches.map((branch) => (
                <option key={branch.id} value={branch.id}>
                  {branch.name} · {branch.code}
                </option>
              ))}
            </SelectInput>
          </label>
          <SelectInput
            aria-label={t('Filter by category')}
            disabled={isMutating}
            onChange={(event) => changeFilters({ categoryId: event.target.value })}
            value={filters.categoryId}
          >
            <option value="">{t('All categories')}</option>
            {visibleCategories.map((category) => (
              <option key={category.id} value={category.id}>
                {category.nameEnglish}
                {category.isActive ? '' : ` (${t('Inactive')})`}
              </option>
            ))}
          </SelectInput>
        </FilterBar>
      )}

      {showCategories ? (
        <section aria-label={t('Service categories')}>
          {canManageMaster && (
            <div className="services-category-actions">
              <ActionButton
                disabled={isBusy}
                onClick={() => setCategoryEditor(null)}
                type="button"
              >
                {t('Add category')}
              </ActionButton>
            </div>
          )}
          <IndexTable
            ariaLabel={t('Service categories')}
            className="service-category-table"
            columns="minmax(180px, 1fr) 100px minmax(140px, auto)"
            empty={t('No categories found')}
            headers={[t('Category'), t('Status'), t('Actions')]}
          >
            {visibleCategories.map((category) => (
              <IndexRow className={!category.isActive ? 'is-muted' : ''} key={category.id}>
                <IndexCell>
                  <strong>{category.nameEnglish}</strong>
                  <small>{category.code}</small>
                </IndexCell>
                <IndexCell>
                  <span className={`status-badge ${category.isActive ? 'is-active' : ''}`}>
                    {category.isActive ? t('Active') : t('Inactive')}
                  </span>
                </IndexCell>
                <IndexCell className="resource-index__actions">
                  {canManageMaster ? (
                    <>
                      <ActionButton
                        disabled={isBusy}
                        onClick={() => setCategoryEditor(category)}
                        type="button"
                      >
                        {t('Edit')}
                      </ActionButton>
                      <ActionButton
                        disabled={isBusy}
                        onClick={() => void handleCategoryStatus(category)}
                        type="button"
                      >
                        {category.isActive ? t('Deactivate') : t('Activate')}
                      </ActionButton>
                    </>
                  ) : (
                    <span className="read-only-label">{t('Read only')}</span>
                  )}
                </IndexCell>
              </IndexRow>
            ))}
          </IndexTable>
        </section>
      ) : isLoading ? (
        <div className="service-loading">
          <span className="loader-ring" />
          <p>{t('Loading service catalog')}</p>
        </div>
      ) : (
        <IndexTable
          ariaLabel={t('Salon services')}
          columns="minmax(200px, 1.8fr) minmax(140px, 1fr) 90px minmax(140px, auto)"
          empty={
            <div>
              <Icon name="services" size={30} />
              <strong>{t('No services found')}</strong>
              <p>{t('Change the filters or create the first service.')}</p>
            </div>
          }
          headers={[
            t('Service'),
            t(
              viewedBranchId
                ? (isBranchView ? 'Your branch price ({currency})' : 'Branch price ({currency})')
                : 'Base price ({currency})',
              {
              currency: currencyCode,
            }),
            t('Status'),
            t('Actions'),
          ]}
        >
          {catalog?.items.map((service) => (
            <IndexRow className={!service.isActive ? 'is-muted' : ''} key={service.id}>
              <IndexCell>
                <strong>{service.nameEnglish}</strong>
                <small>{service.categoryNameEnglish} · {service.durationMinutes} {t('min')} · {service.code}</small>
                <small>
                  {service.branchIds
                    .map((branchId) => branchNamesById.get(branchId))
                    .filter(Boolean)
                    .join(', ') || t('No active branch')}
                </small>
              </IndexCell>
              <IndexCell className="is-numeric">
                {formatPrice(
                  viewedBranchId
                    ? service.branchPrices?.find((price) => price.branchId === viewedBranchId)?.price ?? service.price
                    : service.price,
                  currencySymbol,
                  currencyDecimalDigits,
                )}
                <small>
                  {viewedBranchId && service.branchPrices?.some((price) => price.branchId === viewedBranchId)
                    ? t('Custom price')
                    : t('Base price')}
                </small>
              </IndexCell>
              <IndexCell>
                <span className={`status-badge ${service.isActive ? 'is-active' : ''}`}>
                  {service.isActive ? t('Active') : t('Inactive')}
                </span>
              </IndexCell>
              <IndexCell className="resource-index__actions">
                {canManageMaster ? (
                  <>
                    <ActionButton
                      disabled={isBusy || activeCategories.length === 0 || serviceBranches.length === 0}
                      onClick={() => openServiceEditor(service)}
                      type="button"
                    >
                      {t('Edit')}
                    </ActionButton>
                    <ActionButton
                      disabled={isBusy}
                      onClick={() => void handleServiceStatus(service)}
                      type="button"
                    >
                      {service.isActive ? t('Deactivate') : t('Activate')}
                    </ActionButton>
                  </>
                ) : canEditCurrentBranchPrice && service.isActive ? (
                  <ActionButton
                    disabled={isBusy}
                    onClick={() => setBranchPriceEditor(service)}
                    type="button"
                  >
                    {t('Edit price')}
                  </ActionButton>
                ) : (
                  <span className="read-only-label">{t('Read only')}</span>
                )}
              </IndexCell>
            </IndexRow>
          ))}
        </IndexTable>
      )}
      {!showCategories && !isLoading && catalog && (
        <div className="services-pagination" aria-label={t('Service pages')}>
          <span>
            {t('Showing {start}-{end} of {total}', {
              start: firstRecord, end: lastRecord, total: serviceCount,
            })}
          </span>
          <label>
            {t('Rows per page')}
            <SelectInput
              aria-label={t('Rows per page')}
              value={filters.pageSize}
              onChange={(event) => setFilters((current) => ({
                ...current, page: 1, pageSize: Number(event.target.value),
              }))}
            >
              {[10, 20, 50, 100].map((size) => (
                <option key={size} value={size}>{size}</option>
              ))}
            </SelectInput>
          </label>
          <div className="services-pagination__controls">
            <ActionButton
              disabled={currentPage <= 1}
              type="button"
              variant="secondary"
              onClick={() => setFilters((current) => ({ ...current, page: current.page - 1 }))}
            >
              {t('Previous')}
            </ActionButton>
            <span>{t('Page {page} of {pages}', { page: currentPage, pages: pageCount })}</span>
            <ActionButton
              disabled={currentPage >= pageCount}
              type="button"
              variant="secondary"
              onClick={() => setFilters((current) => ({ ...current, page: current.page + 1 }))}
            >
              {t('Next')}
            </ActionButton>
          </div>
        </div>
      )}

      {categoryEditor !== undefined && token && (
        <ServiceCategoryForm
          category={categoryEditor}
          key={categoryEditor?.id ?? 'new-category'}
          onClose={() => setCategoryEditor(undefined)}
          onSaved={() => {
            setCategoryEditor(undefined);
            refresh();
          }}
          suggestedCode={nextCategoryCode}
          token={token}
        />
      )}

      {branchPriceEditor && token && branch && canEditCurrentBranchPrice && (
        <BranchServicePriceEditor
          key={branchPriceEditor.id}
          token={token}
          service={branchPriceEditor}
          branch={branch}
          currencyCode={currencyCode}
          decimalDigits={currencyDecimalDigits}
          onClose={() => setBranchPriceEditor(null)}
          onSaved={() => {
            setBranchPriceEditor(null);
            refresh();
          }}
        />
      )}

      {serviceEditor !== undefined &&
        canManageMaster &&
        token &&
        activeCategories.length > 0 &&
        serviceBranches.length > 0 && (
          <ServiceForm
            branches={serviceBranches}
            categories={activeCategories}
            currencyCode={currencyCode}
            currencyDecimalDigits={currencyDecimalDigits}
            key={serviceEditor?.id ?? 'new-service'}
            onClose={() => setServiceEditor(undefined)}
            onEditExisting={setServiceEditor}
            onSaved={() => {
              setServiceEditor(undefined);
              refresh();
            }}
            service={serviceEditor}
            services={allServices}
            token={token}
          />
        )}
    </AdminPage>
  );
}

function formatPrice(price: number, currencySymbol: string, decimalDigits: number): string {
  return `${currencySymbol} ${price.toLocaleString(undefined, {
    minimumFractionDigits: decimalDigits,
    maximumFractionDigits: decimalDigits,
  })}`;
}

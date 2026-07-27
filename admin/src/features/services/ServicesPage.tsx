import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { ApiError } from '../../core/apiClient';
import {
  AdminPage,
  FilterBar,
  IndexCell,
  IndexRow,
  IndexTable,
  PageTabs,
} from '../../shared/AdminSystem';
import { Icon, InlineAlert, TextInput,
  ActionButton,
  SelectInput
} from '../../shared/ui';
import { ServiceCategoryForm } from './ServiceCategoryForm';
import { ServiceForm } from './ServiceForm';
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
  categoryId: '',
  includeInactive: false,
  search: '',
};

export function ServicesPage() {
  const { session } = useAuth();
  const [categories, setCategories] = useState<ServiceCategory[]>([]);
  const [catalog, setCatalog] = useState<ServiceListResponse | null>(null);
  const [filters, setFilters] = useState<ServiceFilters>(initialFilters);
  const [searchInput, setSearchInput] = useState('');
  const [isLoading, setIsLoading] = useState(true);
  const [isMutating, setIsMutating] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [categoryEditor, setCategoryEditor] = useState<ServiceCategory | null | undefined>(undefined);
  const [serviceEditor, setServiceEditor] = useState<SalonService | null | undefined>(undefined);
  const requestSequence = useRef(0);

  const token = session?.accessToken;
  const permissions = session?.user.permissions ?? [];
  const canView = permissions.includes('services.view');
  const canManage = permissions.includes('services.manage');
  const isBusy = isLoading || isMutating;

  const activeCategories = useMemo(
    () => categories.filter((category) => category.isActive),
    [categories],
  );
  const visibleCategories = useMemo(
    () => filters.includeInactive ? categories : activeCategories,
    [activeCategories, categories, filters.includeInactive],
  );
  const categoriesById = useMemo(
    () => new Map(categories.map((category) => [category.id, category])),
    [categories],
  );

  const beginReload = useCallback(() => {
    requestSequence.current += 1;
    setIsLoading(true);
    setCatalog(null);
  }, []);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setFilters((current) => ({ ...current, search: searchInput.trim() }));
    }, 300);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  useEffect(() => {
    if (filters.includeInactive || !filters.categoryId || categories.length === 0) return;
    const selectedCategory = categoriesById.get(filters.categoryId);
    if (selectedCategory && !selectedCategory.isActive) {
      beginReload();
      setFilters((current) => ({ ...current, categoryId: '' }));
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

    Promise.all([
      getServiceCategories(token, true),
      getServices(token, filters),
    ])
      .then(([categoryResult, serviceResult]) => {
        if (!isMounted || requestSequence.current !== requestId) return;
        setCategories(categoryResult);
        setCatalog(serviceResult);
      })
      .catch((requestError: unknown) => {
        if (!isMounted || requestSequence.current !== requestId) return;
        setCategories([]);
        setCatalog(null);
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, 'Unable to load services'),
        );
      })
      .finally(() => {
        if (isMounted && requestSequence.current === requestId) setIsLoading(false);
      });

    return () => {
      isMounted = false;
    };
  }, [canView, filters, refreshKey, token]);

  if (!session) return null;

  if (!canView) {
    return (
      <AdminPage title="Services" subtitle="Services access is not available.">
        <section className="panel permission-panel">
          <Icon name="shield" size={30} />
          <h2>Services access is not available</h2>
          <p>Your role does not include the services.view permission.</p>
        </section>
      </AdminPage>
    );
  }

  function refresh() {
    beginReload();
    setRefreshKey((current) => current + 1);
  }

  function handleSearchInputChange(value: string) {
    beginReload();
    setSearchInput(value);
  }

  function changeFilters(change: Partial<ServiceFilters>) {
    beginReload();
    setFilters((current) => ({ ...current, ...change }));
  }

  function openServiceEditor(service: SalonService) {
    if (isBusy) return;
    const category = categoriesById.get(service.categoryId);
    if (!category?.isActive) {
      setError(new ApiError(
        409,
        'Category is inactive',
        'Activate this service category before editing or activating its services.',
      ));
      return;
    }
    setError(null);
    setServiceEditor(service);
  }

  async function handleCategoryStatus(category: ServiceCategory) {
    if (!token || isBusy) return;
    const action = category.isActive ? 'deactivate' : 'activate';
    if (!window.confirm(`Are you sure you want to ${action} ${category.nameEnglish}?`)) return;

    setIsMutating(true);
    setError(null);
    try {
      await changeServiceCategoryStatus(token, category);
      refresh();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, `Unable to ${action} category`),
      );
    } finally {
      setIsMutating(false);
    }
  }

  async function handleServiceStatus(service: SalonService) {
    if (!token || isBusy) return;
    const category = categoriesById.get(service.categoryId);
    if (!service.isActive && !category?.isActive) {
      setError(new ApiError(
        409,
        'Category is inactive',
        'Activate this service category before activating the service.',
      ));
      return;
    }

    const action = service.isActive ? 'deactivate' : 'activate';
    if (!window.confirm(`Are you sure you want to ${action} ${service.nameEnglish}?`)) return;

    setIsMutating(true);
    setError(null);
    try {
      await changeSalonServiceStatus(token, service);
      refresh();
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, `Unable to ${action} service`),
      );
    } finally {
      setIsMutating(false);
    }
  }

  const serviceCount = catalog?.items.length ?? 0;
  const currencyCode = catalog?.currencyCode ?? 'KWD';
  const currencySymbol = catalog?.currencySymbol ?? 'د.ك';
  const currencyDecimalDigits = catalog?.currencyDecimalDigits ?? 3;

  return (
    <AdminPage
      badge={`${serviceCount} service${serviceCount === 1 ? '' : 's'}`}
      breadcrumbs={['Catalog']}
      className="services-page"
      primaryAction={canManage ? (
        <ActionButton disabled={isBusy || !catalog || activeCategories.length === 0} onClick={() => setServiceEditor(null)}>
          Add service
        </ActionButton>
      ) : undefined}
      secondaryActions={canManage ? (
        <ActionButton disabled={isBusy} onClick={() => setCategoryEditor(null)} variant="secondary">
          Add category
        </ActionButton>
      ) : undefined}
      subtitle="Manage service categories, duration, bilingual names, pricing and availability."
      title="Services"
    >
      {error && <InlineAlert title={error.title} message={error.message} />}

      <PageTabs label="Service views">
        <ActionButton aria-selected={!filters.includeInactive} className={!filters.includeInactive ? 'is-active' : ''} onClick={() => changeFilters({ includeInactive: false })} type="button">Active</ActionButton>
        <ActionButton aria-selected={filters.includeInactive} className={filters.includeInactive ? 'is-active' : ''} onClick={() => changeFilters({ includeInactive: true })} type="button">All</ActionButton>
      </PageTabs>

      <FilterBar summary={currencyCode}>
        <TextInput
          aria-label="Search services"
          disabled={isMutating}
          maxLength={maximumSearchLength}
          onChange={(event) => handleSearchInputChange(event.target.value)}
          placeholder="Search code, English or Arabic name"
          value={searchInput}
        />
        <SelectInput
          aria-label="Filter by category"
          disabled={isMutating}
          onChange={(event) => changeFilters({ categoryId: event.target.value })}
          value={filters.categoryId}
        >
          <option value="">All categories</option>
          {visibleCategories.map((category) => (
            <option key={category.id} value={category.id}>
              {category.nameEnglish}{category.isActive ? '' : ' (Inactive)'}
            </option>
          ))}
        </SelectInput>
      </FilterBar>

      <div className="admin-split-grid admin-split-grid--narrow">
        <IndexTable
          ariaLabel="Service categories"
          columns="minmax(180px, 1fr) 82px minmax(120px, auto)"
          empty="No categories found"
          headers={['Category', 'Status', 'Actions']}
        >
          {visibleCategories.map((category) => (
            <IndexRow className={!category.isActive ? 'is-muted' : ''} key={category.id}>
              <IndexCell>
                <strong>{category.nameEnglish}</strong>
                <small>{category.code}</small>
                <small dir="rtl">{category.nameArabic}</small>
              </IndexCell>
              <IndexCell><span className={`status-badge ${category.isActive ? 'is-active' : ''}`}>{category.isActive ? 'Active' : 'Inactive'}</span></IndexCell>
              <IndexCell className="resource-index__actions">
                {canManage ? (
                  <>
                    <ActionButton disabled={isBusy} onClick={() => setCategoryEditor(category)} type="button">Edit</ActionButton>
                    <ActionButton disabled={isBusy} onClick={() => void handleCategoryStatus(category)} type="button">{category.isActive ? 'Deactivate' : 'Activate'}</ActionButton>
                  </>
                ) : <span className="read-only-label">Read only</span>}
              </IndexCell>
            </IndexRow>
          ))}
        </IndexTable>

        {isLoading ? (
          <div className="service-loading"><span className="loader-ring" /><p>Loading service catalog</p></div>
        ) : (
          <IndexTable
            ariaLabel="Salon services"
            columns="minmax(220px, 1.35fr) minmax(170px, 1fr) 90px 110px 86px minmax(150px, auto)"
            empty={(
              <div>
                <Icon name="services" size={30} />
                <strong>No services found</strong>
                <p>Change the filters or create the first service.</p>
              </div>
            )}
            headers={['Service', 'Category', 'Duration', 'Price', 'Status', 'Actions']}
          >
            {catalog?.items.map((service) => (
              <IndexRow className={!service.isActive ? 'is-muted' : ''} key={service.id}>
                <IndexCell>
                  <strong>{service.nameEnglish}</strong>
                  <small>{service.code}</small>
                  <small dir="rtl">{service.nameArabic}</small>
                </IndexCell>
                <IndexCell>
                  <strong>{service.categoryNameEnglish}</strong>
                  <small dir="rtl">{service.categoryNameArabic}</small>
                </IndexCell>
                <IndexCell>{service.durationMinutes} min</IndexCell>
                <IndexCell className="is-numeric">{formatPrice(service.price, currencySymbol, currencyDecimalDigits)}</IndexCell>
                <IndexCell><span className={`status-badge ${service.isActive ? 'is-active' : ''}`}>{service.isActive ? 'Active' : 'Inactive'}</span></IndexCell>
                <IndexCell className="resource-index__actions">
                  {canManage ? (
                    <>
                      <ActionButton disabled={isBusy} onClick={() => openServiceEditor(service)} type="button">Edit</ActionButton>
                      <ActionButton disabled={isBusy} onClick={() => void handleServiceStatus(service)} type="button">{service.isActive ? 'Deactivate' : 'Activate'}</ActionButton>
                    </>
                  ) : <span className="read-only-label">Read only</span>}
                </IndexCell>
              </IndexRow>
            ))}
          </IndexTable>
        )}
      </div>

      {categoryEditor !== undefined && token && (
        <ServiceCategoryForm
          category={categoryEditor}
          key={categoryEditor?.id ?? 'new-category'}
          onClose={() => setCategoryEditor(undefined)}
          onSaved={() => {
            setCategoryEditor(undefined);
            refresh();
          }}
          token={token}
        />
      )}

      {serviceEditor !== undefined && token && activeCategories.length > 0 && (
        <ServiceForm
          categories={activeCategories}
          currencyCode={currencyCode}
          currencyDecimalDigits={currencyDecimalDigits}
          key={serviceEditor?.id ?? 'new-service'}
          onClose={() => setServiceEditor(undefined)}
          onSaved={() => {
            setServiceEditor(undefined);
            refresh();
          }}
          service={serviceEditor}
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

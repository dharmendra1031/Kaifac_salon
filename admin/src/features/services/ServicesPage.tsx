import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { ApiError } from '../../core/apiClient';
import { PageHeader } from '../../shared/PageHeader';
import { Button, Icon, InlineAlert, TextInput } from '../../shared/ui';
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
      <div className="dashboard-content services-page">
        <section className="panel permission-panel">
          <Icon name="shield" size={30} />
          <h1>Services access is not available</h1>
          <p>Your role does not include the services.view permission.</p>
        </section>
      </div>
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
    <div className="dashboard-content services-page">
      <PageHeader
        breadcrumbs={['Catalog']}
        title="Services"
        subtitle="Manage service categories, duration, bilingual names, pricing and availability."
        badge={`${serviceCount} service${serviceCount === 1 ? '' : 's'}`}
        secondaryActions={canManage ? (
          <Button disabled={isBusy} onClick={() => setCategoryEditor(null)} variant="secondary">
            Add category
          </Button>
        ) : undefined}
        primaryAction={canManage ? (
          <Button
            disabled={isBusy || !catalog || activeCategories.length === 0}
            onClick={() => setServiceEditor(null)}
          >
            Add service
          </Button>
        ) : undefined}
      />

      {error && <InlineAlert title={error.title} message={error.message} />}

      <section className="resource-index services-resource-index">
        <div className="resource-index__tabs" aria-label="Service views">
          <button
            className={!filters.includeInactive ? 'is-active' : ''}
            onClick={() => changeFilters({ includeInactive: false })}
            type="button"
          >
            Active
          </button>
          <button
            className={filters.includeInactive ? 'is-active' : ''}
            onClick={() => changeFilters({ includeInactive: true })}
            type="button"
          >
            All
          </button>
        </div>

        <div className="resource-index__toolbar" aria-label="Service filters">
          <div className="resource-index__search service-search">
            <TextInput
              aria-label="Search services"
              disabled={isMutating}
              maxLength={maximumSearchLength}
              onChange={(event) => handleSearchInputChange(event.target.value)}
              placeholder="Search code, English or Arabic name"
              value={searchInput}
            />
          </div>
          <select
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
          </select>
          <span className="resource-index__meta">{currencyCode}</span>
        </div>

        <div className="services-layout">
          <aside className="category-panel">
            <header className="shopify-section__header">
              <div>
                <h2>Categories</h2>
                <p>{visibleCategories.length} visible</p>
              </div>
            </header>
            <div className="category-list">
              {visibleCategories.length === 0 && !isLoading ? (
                <div className="empty-state empty-state--small">
                  <Icon name="services" size={26} />
                  <strong>No categories found</strong>
                  <p>Create or reactivate a category before adding services.</p>
                </div>
              ) : visibleCategories.map((category) => (
                <article className={`category-item ${category.isActive ? '' : 'is-inactive'}`} key={category.id}>
                  <div>
                    <span className="category-code">{category.code}</span>
                    <strong>{category.nameEnglish}</strong>
                    <p dir="rtl">{category.nameArabic}</p>
                  </div>
                  <span className={`status-badge ${category.isActive ? 'is-active' : ''}`}>
                    {category.isActive ? 'Active' : 'Inactive'}
                  </span>
                  {canManage && (
                    <div className="row-actions">
                      <button disabled={isBusy} onClick={() => setCategoryEditor(category)} type="button">Edit</button>
                      <button disabled={isBusy} onClick={() => void handleCategoryStatus(category)} type="button">
                        {category.isActive ? 'Deactivate' : 'Activate'}
                      </button>
                    </div>
                  )}
                </article>
              ))}
            </div>
          </aside>

          <section className="service-list-panel">
            {isLoading ? (
              <div className="service-loading">
                <span className="loader-ring" />
                <p>Loading service catalog</p>
              </div>
            ) : catalog?.items.length ? (
              <div className="service-table" role="table" aria-label="Salon services">
                <div className="service-table__header" role="row">
                  <span>Service</span>
                  <span>Category</span>
                  <span>Duration</span>
                  <span>Price</span>
                  <span>Status</span>
                  <span>Actions</span>
                </div>
                {catalog.items.map((service) => (
                  <article className={`service-row ${service.isActive ? '' : 'is-inactive'}`} key={service.id} role="row">
                    <div className="service-name-cell" role="cell">
                      <span className="service-code">{service.code}</span>
                      <strong>{service.nameEnglish}</strong>
                      <p dir="rtl">{service.nameArabic}</p>
                    </div>
                    <div className="service-category-cell" role="cell">
                      <strong>{service.categoryNameEnglish}</strong>
                      <span dir="rtl">{service.categoryNameArabic}</span>
                    </div>
                    <span role="cell">{service.durationMinutes} min</span>
                    <strong className="service-price" role="cell">
                      {formatPrice(service.price, currencySymbol, currencyDecimalDigits)}
                    </strong>
                    <span role="cell">
                      <span className={`status-badge ${service.isActive ? 'is-active' : ''}`}>
                        {service.isActive ? 'Active' : 'Inactive'}
                      </span>
                    </span>
                    <div className="row-actions" role="cell">
                      {canManage ? (
                        <>
                          <button disabled={isBusy} onClick={() => openServiceEditor(service)} type="button">Edit</button>
                          <button disabled={isBusy} onClick={() => void handleServiceStatus(service)} type="button">
                            {service.isActive ? 'Deactivate' : 'Activate'}
                          </button>
                        </>
                      ) : <span className="read-only-label">Read only</span>}
                    </div>
                  </article>
                ))}
              </div>
            ) : (
              <div className="empty-state">
                <Icon name="services" size={30} />
                <strong>No services found</strong>
                <p>Change the filters or create the first service.</p>
              </div>
            )}
          </section>
        </div>
      </section>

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
    </div>
  );
}

function formatPrice(price: number, currencySymbol: string, decimalDigits: number): string {
  return `${currencySymbol} ${price.toLocaleString(undefined, {
    minimumFractionDigits: decimalDigits,
    maximumFractionDigits: decimalDigits,
  })}`;
}

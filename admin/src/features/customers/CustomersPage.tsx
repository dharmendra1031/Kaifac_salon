import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { ApiError } from '../../core/apiClient';
import { PageHeader } from '../../shared/PageHeader';
import { Button, Icon, InlineAlert, TextInput } from '../../shared/ui';
import { CustomerDetailsPanel } from './CustomerDetailsPanel';
import { CustomerForm } from './CustomerForm';
import {
  changeCustomerStatus,
  getCustomer,
  getCustomerOptions,
  getCustomers,
} from './customersApi';
import type {
  Customer,
  CustomerFilters,
  CustomerListResponse,
  CustomerOptions,
  CustomerSummary,
} from './customerTypes';

const initialFilters: CustomerFilters = {
  page: 1,
  pageSize: 20,
  includeInactive: false,
  birthdayMonth: '',
  search: '',
};

const months = [
  'January',
  'February',
  'March',
  'April',
  'May',
  'June',
  'July',
  'August',
  'September',
  'October',
  'November',
  'December',
];

type CustomerOpenMode = 'view' | 'edit';

export function CustomersPage() {
  const { session } = useAuth();
  const [options, setOptions] = useState<CustomerOptions | null>(null);
  const [list, setList] = useState<CustomerListResponse | null>(null);
  const [filters, setFilters] = useState<CustomerFilters>(initialFilters);
  const [searchInput, setSearchInput] = useState('');
  const [selectedIds, setSelectedIds] = useState<Set<string>>(() => new Set());
  const [isOptionsLoading, setIsOptionsLoading] = useState(true);
  const [isListLoading, setIsListLoading] = useState(true);
  const [isDetailLoading, setIsDetailLoading] = useState(false);
  const [isMutating, setIsMutating] = useState(false);
  const [optionsError, setOptionsError] = useState<ApiError | null>(null);
  const [listError, setListError] = useState<ApiError | null>(null);
  const [actionError, setActionError] = useState<ApiError | null>(null);
  const [refreshKey, setRefreshKey] = useState(0);
  const [optionsRetryKey, setOptionsRetryKey] = useState(0);
  const [selectedCustomer, setSelectedCustomer] = useState<Customer | null>(null);
  const [customerEditor, setCustomerEditor] = useState<Customer | null | undefined>(
    undefined,
  );
  const listRequestSequence = useRef(0);
  const detailRequestSequence = useRef(0);

  const token = session?.accessToken;
  const permissions = session?.user.permissions ?? [];
  const canView = permissions.includes('customers.view');
  const canManage = permissions.includes('customers.manage');
  const isBusy =
    isOptionsLoading || isListLoading || isDetailLoading || isMutating;
  const visibleError = actionError ?? optionsError;

  const beginListReload = useCallback(() => {
    listRequestSequence.current += 1;
    setSelectedIds(new Set());
    setIsListLoading(true);
    setList(null);
    setListError(null);
  }, []);

  useEffect(() => {
    return () => {
      detailRequestSequence.current += 1;
    };
  }, []);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setFilters((current) => ({
        ...current,
        page: 1,
        search: searchInput.trim(),
      }));
    }, 300);

    return () => window.clearTimeout(timer);
  }, [searchInput]);

  useEffect(() => {
    if (!token || !canView) {
      setOptions(null);
      setOptionsError(null);
      setIsOptionsLoading(false);
      return;
    }

    let isMounted = true;
    setIsOptionsLoading(true);
    setOptionsError(null);

    getCustomerOptions(token)
      .then((result) => {
        if (!isMounted) return;
        setOptions(result);
      })
      .catch((requestError: unknown) => {
        if (!isMounted) return;
        setOptions(null);
        setOptionsError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, 'Unable to load customer settings'),
        );
      })
      .finally(() => {
        if (isMounted) setIsOptionsLoading(false);
      });

    return () => {
      isMounted = false;
    };
  }, [canView, optionsRetryKey, token]);

  useEffect(() => {
    if (!token || !canView) {
      listRequestSequence.current += 1;
      setList(null);
      setListError(null);
      setIsListLoading(false);
      return;
    }

    const requestId = ++listRequestSequence.current;
    let isMounted = true;
    setIsListLoading(true);
    setList(null);
    setListError(null);

    getCustomers(token, filters)
      .then((result) => {
        if (!isMounted || listRequestSequence.current !== requestId) return;

        if (result.totalPages > 0 && filters.page > result.totalPages) {
          beginListReload();
          setFilters((current) => ({ ...current, page: result.totalPages }));
          return;
        }

        setList(result);
      })
      .catch((requestError: unknown) => {
        if (!isMounted || listRequestSequence.current !== requestId) return;
        setList(null);
        setListError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, 'Unable to load customers'),
        );
      })
      .finally(() => {
        if (isMounted && listRequestSequence.current === requestId) {
          setIsListLoading(false);
        }
      });

    return () => {
      isMounted = false;
    };
  }, [beginListReload, canView, filters, refreshKey, token]);

  const customerCountLabel = useMemo(() => {
    if (isListLoading) return 'Loading…';
    const count = list?.totalCount ?? 0;
    return `${count} customer${count === 1 ? '' : 's'}`;
  }, [isListLoading, list?.totalCount]);

  const selectedRows = useMemo(
    () => list?.items.filter((customer) => selectedIds.has(customer.id)) ?? [],
    [list?.items, selectedIds],
  );

  const allVisibleSelected = Boolean(
    list?.items.length && list.items.every((customer) => selectedIds.has(customer.id)),
  );

  if (!session) return null;

  if (!canView) {
    return (
      <div className="dashboard-content customers-page">
        <section className="panel permission-panel">
          <Icon name="shield" size={30} />
          <h1>Customer access is not available</h1>
          <p>Your role does not include the customers.view permission.</p>
        </section>
      </div>
    );
  }

  function refresh() {
    setActionError(null);
    beginListReload();
    setRefreshKey((current) => current + 1);
  }

  function retryOptions() {
    setOptionsError(null);
    setActionError(null);
    setIsOptionsLoading(true);
    setOptionsRetryKey((current) => current + 1);
  }

  function changeFilters(change: Partial<CustomerFilters>) {
    beginListReload();
    setActionError(null);
    setFilters((current) => ({
      ...current,
      ...change,
      page: change.page ?? 1,
    }));
  }

  function handleSearchChange(value: string) {
    beginListReload();
    setActionError(null);
    setSearchInput(value);
  }

  function toggleSelection(customerId: string) {
    setSelectedIds((current) => {
      const next = new Set(current);
      if (next.has(customerId)) next.delete(customerId);
      else next.add(customerId);
      return next;
    });
  }

  function toggleAllVisible() {
    setSelectedIds((current) => {
      const next = new Set(current);
      if (allVisibleSelected) {
        list?.items.forEach((customer) => next.delete(customer.id));
      } else {
        list?.items.forEach((customer) => next.add(customer.id));
      }
      return next;
    });
  }

  async function openCustomer(customer: CustomerSummary, mode: CustomerOpenMode) {
    if (!token || !options || isBusy || (mode === 'edit' && !canManage)) return;

    const requestId = ++detailRequestSequence.current;
    setIsDetailLoading(true);
    setActionError(null);

    try {
      const detail = await getCustomer(token, customer.id);
      if (detailRequestSequence.current !== requestId) return;

      if (mode === 'view') setSelectedCustomer(detail);
      else setCustomerEditor(detail);
    } catch (requestError) {
      if (detailRequestSequence.current !== requestId) return;
      setActionError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to load customer details'),
      );
    } finally {
      if (detailRequestSequence.current === requestId) setIsDetailLoading(false);
    }
  }

  async function handleStatusChange(customer: CustomerSummary) {
    if (!token || isBusy) return;
    const action = customer.isActive ? 'deactivate' : 'activate';
    if (!window.confirm(`Are you sure you want to ${action} ${customer.fullName}?`)) {
      return;
    }

    setIsMutating(true);
    setActionError(null);
    try {
      const updated = await changeCustomerStatus(token, customer);
      if (selectedCustomer?.id === updated.id) setSelectedCustomer(updated);
      refresh();
    } catch (requestError) {
      setActionError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, `Unable to ${action} customer`),
      );
    } finally {
      setIsMutating(false);
    }
  }

  async function handleBulkStatusChange(makeActive: boolean) {
    if (!token || isBusy || selectedRows.length === 0) return;
    const rowsToChange = selectedRows.filter((customer) => customer.isActive !== makeActive);
    if (rowsToChange.length === 0) {
      setSelectedIds(new Set());
      return;
    }

    const action = makeActive ? 'activate' : 'deactivate';
    if (!window.confirm(`${action} ${rowsToChange.length} selected customer(s)?`)) return;

    setIsMutating(true);
    setActionError(null);
    try {
      await Promise.all(rowsToChange.map((customer) => changeCustomerStatus(token, customer)));
      refresh();
    } catch (requestError) {
      setActionError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, `Unable to ${action} selected customers`),
      );
    } finally {
      setIsMutating(false);
    }
  }

  const phonePrefix = options?.phoneCountryCode ?? '';

  return (
    <div className="dashboard-content customers-page">
      <PageHeader
        badge={customerCountLabel}
        breadcrumbs={['Customers']}
        primaryAction={canManage ? (
          <Button
            disabled={isBusy || !options}
            leadingIcon="customers"
            onClick={() => setCustomerEditor(null)}
          >
            Add customer
          </Button>
        ) : undefined}
        secondaryActions={(
          <Button disabled={isBusy} onClick={refresh} variant="secondary">
            Refresh
          </Button>
        )}
        subtitle="Manage customer profiles, contact details and visit history."
        title="Customers"
      />

      {visibleError && (
        <>
          <InlineAlert title={visibleError.title} message={visibleError.message} />
          {optionsError && (
            <div className="customer-error-actions">
              <Button
                disabled={isOptionsLoading}
                onClick={retryOptions}
                variant="secondary"
              >
                Reload customer settings
              </Button>
            </div>
          )}
        </>
      )}

      <section className="resource-index" aria-label="Customers">
        <div className="resource-index__tabs" role="tablist" aria-label="Customer views">
          <button
            aria-selected={!filters.includeInactive}
            className={!filters.includeInactive ? 'is-active' : ''}
            disabled={isMutating}
            onClick={() => changeFilters({ includeInactive: false })}
            role="tab"
            type="button"
          >
            Active
          </button>
          <button
            aria-selected={filters.includeInactive}
            className={filters.includeInactive ? 'is-active' : ''}
            disabled={isMutating}
            onClick={() => changeFilters({ includeInactive: true })}
            role="tab"
            type="button"
          >
            All customers
          </button>
        </div>

        <div className="resource-index__toolbar" aria-label="Customer filters">
          <div className="resource-index__search">
            <TextInput
              aria-label="Search customers"
              disabled={isMutating}
              maxLength={100}
              onChange={(event) => handleSearchChange(event.target.value)}
              placeholder="Search name, code, mobile or email"
              value={searchInput}
            />
          </div>

          <select
            aria-label="Filter by birthday month"
            disabled={isMutating}
            onChange={(event) => changeFilters({ birthdayMonth: event.target.value })}
            value={filters.birthdayMonth}
          >
            <option value="">All birthdays</option>
            {months.map((month, index) => (
              <option key={month} value={String(index + 1)}>
                {month} birthdays
              </option>
            ))}
          </select>

          <span className="resource-index__meta">
            Page {list?.page ?? filters.page} · {customerCountLabel}
          </span>
        </div>

        {selectedRows.length > 0 && canManage && (
          <div className="resource-index__selection" role="status">
            <strong>{selectedRows.length} selected</strong>
            <div>
              <Button
                disabled={isBusy}
                onClick={() => void handleBulkStatusChange(true)}
                variant="secondary"
              >
                Activate
              </Button>
              <Button
                disabled={isBusy}
                onClick={() => void handleBulkStatusChange(false)}
                variant="secondary"
              >
                Deactivate
              </Button>
              <Button onClick={() => setSelectedIds(new Set())} variant="ghost">
                Clear
              </Button>
            </div>
          </div>
        )}

        {isListLoading ? (
          <div className="customer-loading">
            <span className="loader-ring" />
            <p>Loading customers</p>
          </div>
        ) : listError ? (
          <div className="empty-state customer-empty-state">
            <Icon name="alert" size={32} />
            <strong>Customer directory could not be loaded</strong>
            <p>{listError.message}</p>
            <Button onClick={refresh} variant="secondary">Try again</Button>
          </div>
        ) : list?.items.length ? (
          <div className="resource-index__scroll">
            <div className="resource-index__table" role="table" aria-label="Customers">
              <div className="resource-index__head" role="row">
                <label className="resource-index__checkbox">
                  <input
                    aria-label="Select all customers on this page"
                    checked={allVisibleSelected}
                    onChange={toggleAllVisible}
                    type="checkbox"
                  />
                </label>
                <span>Customer</span>
                <span>Contact</span>
                <span>Birthday</span>
                <span>Last visit</span>
                <span>Actions</span>
              </div>

              {list.items.map((customer) => (
                <article
                  className={`resource-index__row ${selectedIds.has(customer.id) ? 'is-selected' : ''}`}
                  key={customer.id}
                  role="row"
                >
                  <label className="resource-index__checkbox" role="cell">
                    <input
                      aria-label={`Select ${customer.fullName}`}
                      checked={selectedIds.has(customer.id)}
                      onChange={() => toggleSelection(customer.id)}
                      type="checkbox"
                    />
                  </label>

                  <div className="resource-index__primary" role="cell">
                    <span className="customer-avatar">{initials(customer.fullName)}</span>
                    <span>
                      <button
                        className="resource-index__primary-link"
                        disabled={isBusy || !options}
                        onClick={() => void openCustomer(customer, 'view')}
                        type="button"
                      >
                        {customer.fullName}
                      </button>
                      <small>
                        {customer.code} · {customer.isActive ? 'Active' : 'Inactive'}
                      </small>
                    </span>
                  </div>

                  <div className="customer-contact-cell" role="cell">
                    <strong>{phonePrefix ? `${phonePrefix} ` : ''}{customer.mobile}</strong>
                    <span>{customer.email || 'No email'}</span>
                  </div>

                  <span role="cell">{formatDate(customer.dateOfBirth) || '—'}</span>
                  <span role="cell">
                    {customer.lastVisitAtUtc
                      ? formatDateTime(customer.lastVisitAtUtc, options?.timeZoneId)
                      : 'No visits'}
                  </span>

                  <div className="resource-index__actions" role="cell">
                    <button
                      disabled={isBusy || !options}
                      onClick={() => void openCustomer(customer, 'view')}
                      type="button"
                    >
                      View
                    </button>
                    {canManage && (
                      <>
                        <button
                          disabled={isBusy || !options}
                          onClick={() => void openCustomer(customer, 'edit')}
                          type="button"
                        >
                          Edit
                        </button>
                        <button
                          disabled={isBusy}
                          onClick={() => void handleStatusChange(customer)}
                          type="button"
                        >
                          {customer.isActive ? 'Deactivate' : 'Activate'}
                        </button>
                      </>
                    )}
                  </div>
                </article>
              ))}
            </div>
          </div>
        ) : (
          <div className="empty-state customer-empty-state">
            <Icon name="customers" size={32} />
            <strong>No customers found</strong>
            <p>
              {searchInput || filters.birthdayMonth || filters.includeInactive
                ? 'Change the filters or search term.'
                : 'Create the first customer profile for this salon.'}
            </p>
          </div>
        )}

        {list && list.totalPages > 1 && (
          <footer className="resource-index__pagination" aria-label="Customer pages">
            <Button
              disabled={isBusy || list.page <= 1}
              onClick={() => changeFilters({ page: list.page - 1 })}
              variant="secondary"
            >
              Previous
            </Button>
            <span>
              Page <strong>{list.page}</strong> of <strong>{list.totalPages}</strong>
            </span>
            <Button
              disabled={isBusy || list.page >= list.totalPages}
              onClick={() => changeFilters({ page: list.page + 1 })}
              variant="secondary"
            >
              Next
            </Button>
          </footer>
        )}
      </section>

      {selectedCustomer && options && (
        <CustomerDetailsPanel
          canManage={canManage}
          customer={selectedCustomer}
          onClose={() => setSelectedCustomer(null)}
          onEdit={() => {
            setCustomerEditor(selectedCustomer);
            setSelectedCustomer(null);
          }}
          options={options}
        />
      )}

      {customerEditor !== undefined && token && options && (
        <CustomerForm
          customer={customerEditor}
          key={customerEditor?.id ?? 'new-customer'}
          onClose={() => setCustomerEditor(undefined)}
          onSaved={(savedCustomer) => {
            setCustomerEditor(undefined);
            setSelectedCustomer(savedCustomer);
            setActionError(null);
            refresh();
          }}
          options={options}
          token={token}
        />
      )}
    </div>
  );
}

function initials(value: string): string {
  return value
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('');
}

function formatDate(value: string | null): string | null {
  if (!value) return null;
  const date = new Date(`${value}T00:00:00`);
  return Number.isNaN(date.getTime())
    ? value
    : date.toLocaleDateString(undefined, {
        day: '2-digit',
        month: 'short',
        year: 'numeric',
      });
}

function formatDateTime(value: string, timeZoneId?: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  if (!timeZoneId) return 'Salon timezone unavailable';

  try {
    return date.toLocaleDateString(undefined, {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
      timeZone: timeZoneId,
    });
  } catch (error) {
    if (error instanceof RangeError) return 'Salon timezone unavailable';
    throw error;
  }
}

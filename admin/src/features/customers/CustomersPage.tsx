import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { ApiError } from '../../core/apiClient';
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

  if (!session) {
    return null;
  }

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

  async function openCustomer(customer: CustomerSummary, mode: CustomerOpenMode) {
    if (!token || !options || isBusy || (mode === 'edit' && !canManage)) return;

    const requestId = ++detailRequestSequence.current;
    setIsDetailLoading(true);
    setActionError(null);

    try {
      const detail = await getCustomer(token, customer.id);
      if (detailRequestSequence.current !== requestId) return;

      if (mode === 'view') {
        setSelectedCustomer(detail);
      } else {
        setCustomerEditor(detail);
      }
    } catch (requestError) {
      if (detailRequestSequence.current !== requestId) return;
      setActionError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, 'Unable to load customer details'),
      );
    } finally {
      if (detailRequestSequence.current === requestId) {
        setIsDetailLoading(false);
      }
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
      if (selectedCustomer?.id === updated.id) {
        setSelectedCustomer(updated);
      }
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

  const phonePrefix = options?.phoneCountryCode ?? '';

  return (
    <div className="dashboard-content customers-page">
      <section className="customers-hero">
        <div>
          <span className="eyebrow">Customer master</span>
          <h1>Customers</h1>
          <p>
            Manage salon customer profiles, contact preferences and future visit history.
          </p>
        </div>
        {canManage && (
          <Button
            disabled={isBusy || !options}
            onClick={() => setCustomerEditor(null)}
          >
            + Add customer
          </Button>
        )}
      </section>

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

      <section className="panel customer-toolbar" aria-label="Customer filters">
        <div className="customer-search">
          <TextInput
            aria-label="Search customers"
            disabled={isMutating}
            maxLength={100}
            onChange={(event) => handleSearchChange(event.target.value)}
            placeholder="Search name, code, mobile or email"
            value={searchInput}
          />
        </div>

        <span className="select-shell customer-filter-select">
          <select
            aria-label="Filter by birthday month"
            disabled={isMutating}
            onChange={(event) =>
              changeFilters({ birthdayMonth: event.target.value })
            }
            value={filters.birthdayMonth}
          >
            <option value="">All birthdays</option>
            {months.map((month, index) => (
              <option key={month} value={String(index + 1)}>
                {month} birthdays
              </option>
            ))}
          </select>
        </span>

        <label className="inactive-filter">
          <input
            checked={filters.includeInactive}
            disabled={isMutating}
            onChange={(event) =>
              changeFilters({ includeInactive: event.target.checked })
            }
            type="checkbox"
          />
          <span>Show inactive</span>
        </label>

        <span className="customer-count">{customerCountLabel}</span>
      </section>

      <section className="panel customer-list-panel">
        <header className="section-heading">
          <div>
            <span className="eyebrow">Directory</span>
            <h2>Customer profiles</h2>
          </div>
          <span>Page {list?.page ?? filters.page}</span>
        </header>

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
          <div className="customer-table" role="table" aria-label="Customers">
            <div className="customer-table__header" role="row">
              <span>Customer</span>
              <span>Contact</span>
              <span>Birthday</span>
              <span>Last visit</span>
              <span>Status</span>
              <span>Actions</span>
            </div>

            {list.items.map((customer) => (
              <article
                className={`customer-row ${customer.isActive ? '' : 'is-inactive'}`}
                key={customer.id}
                role="row"
              >
                <div className="customer-name-cell" role="cell">
                  <span className="customer-avatar">{initials(customer.fullName)}</span>
                  <span>
                    <strong>{customer.fullName}</strong>
                    <small>{customer.code}</small>
                  </span>
                </div>

                <div className="customer-contact-cell" role="cell">
                  <strong>
                    {phonePrefix ? `${phonePrefix} ` : ''}{customer.mobile}
                  </strong>
                  <span>{customer.email || 'No email'}</span>
                </div>

                <span role="cell">{formatDate(customer.dateOfBirth) || '—'}</span>
                <span role="cell">
                  {customer.lastVisitAtUtc
                    ? formatDateTime(customer.lastVisitAtUtc, options?.timeZoneId)
                    : 'No visits'}
                </span>

                <span role="cell">
                  <span className={`status-badge ${customer.isActive ? 'is-active' : ''}`}>
                    {customer.isActive ? 'Active' : 'Inactive'}
                  </span>
                </span>

                <div className="row-actions" role="cell">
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
          <footer className="customer-pagination" aria-label="Customer pages">
            <Button
              disabled={isBusy || list.page <= 1}
              onClick={() => changeFilters({ page: list.page - 1 })}
              variant="ghost"
            >
              Previous
            </Button>
            <span>
              Page <strong>{list.page}</strong> of <strong>{list.totalPages}</strong>
            </span>
            <Button
              disabled={isBusy || list.page >= list.totalPages}
              onClick={() => changeFilters({ page: list.page + 1 })}
              variant="ghost"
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
    if (error instanceof RangeError) {
      return 'Salon timezone unavailable';
    }

    throw error;
  }
}

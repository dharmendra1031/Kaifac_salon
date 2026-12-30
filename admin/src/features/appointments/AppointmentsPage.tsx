import { DateInput } from '../../../../shared/DateInput';
import { type FormEvent, useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { requireEntityId } from '../../shared/entityIds';
import { phoneLengthError } from '../../shared/phone';
import { AdminPage, FilterBar, FormCard, PageTabs } from '../../shared/AdminSystem';
import {
  ActionButton,
  Icon,
  InlineAlert,
  SelectInput,
  TextInput,
} from '../../shared/ui';
import { getCustomers } from '../customers/customersApi';
import type { CustomerSummary } from '../customers/customerTypes';
import { AppointmentDetailsPanel } from './AppointmentDetailsPanel';
import { AppointmentEditor as AppointmentEditorView } from './AppointmentEditor';
import {
  createAppointmentDraft,
  createAppointmentClientKey,
  createAppointmentServiceDraft,
  validateAppointmentDraft,
  type AppointmentDraft,
  type AppointmentServiceDraft,
} from './appointmentDraft';
import { AppointmentList, AppointmentPagination, CalendarWorkspace } from './AppointmentViews';
import { loadAllAppointmentPages } from './loadAllAppointmentPages';
import {
  changeAppointmentLifecycle,
  createAppointment,
  getAppointment,
  getAppointmentEditorOptions,
  getAppointmentOptions,
  getAppointments,
  searchAvailableSlots,
  updateAppointment,
  type LifecycleAction,
} from './appointmentsApi';
import type {
  AppointmentAvailableSlot,
  AppointmentDetails,
  AppointmentFilters,
  AppointmentOptions,
  AppointmentSlotCombination,
  AppointmentStatus,
  AppointmentSummary,
  SaveAppointmentPayload,
} from './appointmentTypes';

type ViewMode = 'calendar' | 'list';

const statuses: AppointmentStatus[] = [
  'BOOKED',
  'CONFIRMED',
  'CHECKED_IN',
  'IN_SERVICE',
  'COMPLETED',
  'CANCELLED',
  'NO_SHOW',
];

function browserTodayIso(): string {
  const date = new Date();
  return new Date(date.getTime() - date.getTimezoneOffset() * 60_000).toISOString().slice(0, 10);
}

function addDays(value: string, days: number): string {
  const date = new Date(`${value}T00:00:00Z`);
  date.setUTCDate(date.getUTCDate() + days);
  return date.toISOString().slice(0, 10);
}

export function AppointmentsPage() {
  const { session } = useAuth();
  const { locale, t } = useLocale();
  const token = session?.accessToken;
  const permissions = new Set(session?.user.permissions ?? []);
  const canManage = permissions.has('appointments.manage');
  const canComplete = permissions.has('appointments.complete');
  const canCancel = permissions.has('appointments.cancel');

  const [options, setOptions] = useState<AppointmentOptions | null>(null);
  const [editorOptions, setEditorOptions] = useState<AppointmentOptions | null>(null);
  const [appointments, setAppointments] = useState<AppointmentSummary[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [view, setView] = useState<ViewMode>('calendar');
  const [filters, setFilters] = useState<AppointmentFilters>({
    branchId: String(session?.user.currentBranchId ?? session?.user.defaultBranchId ?? ''),
    from: '',
    to: '',
    status: '',
    employeeId: '',
    source: '',
    search: '',
    page: 1,
    pageSize: 100,
  });
  const [searchInput, setSearchInput] = useState('');
  const [selected, setSelected] = useState<AppointmentDetails | null>(null);
  const [editor, setEditor] = useState<AppointmentDraft | null>(null);
  const [customerResults, setCustomerResults] = useState<CustomerSummary[]>([]);
  const [slotResults, setSlotResults] = useState<AppointmentAvailableSlot[]>([]);
  const [slotsTruncated, setSlotsTruncated] = useState(false);
  const [isOptionsLoading, setIsOptionsLoading] = useState(true);
  const [isEditorOptionsLoading, setIsEditorOptionsLoading] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [isDetailLoading, setIsDetailLoading] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [isSearchingSlots, setIsSearchingSlots] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState('');
  const [refreshKey, setRefreshKey] = useState(0);
  const listSequence = useRef(0);
  const customerSequence = useRef(0);
  const optionsSequence = useRef(0);
  const editorOptionsSequence = useRef(0);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setFilters((current) => ({
        ...current,
        search: searchInput.trim(),
        page: 1,
      }));
    }, 250);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  useEffect(
    () => () => {
      listSequence.current += 1;
      customerSequence.current += 1;
      optionsSequence.current += 1;
      editorOptionsSequence.current += 1;
    },
    [],
  );

  useEffect(() => {
    if (!token || !filters.branchId) return;
    const requestId = ++optionsSequence.current;
    setIsOptionsLoading(true);
    setError(null);
    getAppointmentOptions(token, filters.branchId)
      .then((result) => {
        if (optionsSequence.current !== requestId) return;
        setOptions(result);
        setFilters((current) => ({
          ...current,
          from: current.from || result.todayLocalDate,
          to: current.to || addDays(result.todayLocalDate, 6),
          employeeId: result.employees.some(
            (employee) => employee.id === Number(current.employeeId),
          )
            ? current.employeeId
            : '',
        }));
      })
      .catch((requestError) => {
        if (optionsSequence.current === requestId)
          setError(asApiError(requestError, t('Unable to load appointment options')));
      })
      .finally(() => {
        if (optionsSequence.current === requestId) setIsOptionsLoading(false);
      });
  }, [filters.branchId, t, token]);

  useEffect(() => {
    if (!token || !editor) {
      editorOptionsSequence.current += 1;
      setEditorOptions(null);
      setIsEditorOptionsLoading(false);
      return;
    }
    const requestId = ++editorOptionsSequence.current;
    setIsEditorOptionsLoading(true);
    setError(null);
    getAppointmentEditorOptions(token, editor.branchId, editor.date)
      .then((result) => {
        if (editorOptionsSequence.current !== requestId) return;
        setEditorOptions(result);
        setEditor((current) =>
          current
            ? {
                ...current,
                date: current.date || result.todayLocalDate,
              }
            : current,
        );
      })
      .catch((requestError) => {
        if (editorOptionsSequence.current === requestId)
          setError(asApiError(requestError, t('Unable to load appointment editor options')));
      })
      .finally(() => {
        if (editorOptionsSequence.current === requestId) setIsEditorOptionsLoading(false);
      });
  }, [editor?.branchId, editor?.date, t, token]);

  const loadAppointments = useCallback(async () => {
    if (!token || !filters.branchId || !filters.from || !filters.to) return;
    const requestId = ++listSequence.current;
    setIsLoading(true);
    setError(null);
    try {
      const requestFilters = view === 'calendar' ? { ...filters, page: 1 } : filters;
      const result = await getAppointments(token, requestFilters);
      const items = view === 'calendar'
        ? await loadAllAppointmentPages((page) =>
            page === 1
              ? Promise.resolve(result)
              : getAppointments(token, { ...requestFilters, page }),
          )
        : result.items;
      if (listSequence.current !== requestId) return;
      const lastPage = Math.max(1, result.totalPages);
      if (view === 'list' && filters.page > lastPage) {
        setFilters((current) => ({ ...current, page: lastPage }));
        return;
      }
      setAppointments(items);
      setTotalCount(result.totalCount);
      setTotalPages(view === 'calendar' ? 1 : result.totalPages);
    } catch (requestError) {
      if (listSequence.current === requestId) {
        setAppointments([]);
        setTotalCount(0);
        setTotalPages(1);
        setError(asApiError(requestError, t('Unable to load appointments')));
      }
    } finally {
      if (listSequence.current === requestId) setIsLoading(false);
    }
  }, [filters, t, token, view]);

  useEffect(() => {
    void loadAppointments();
  }, [loadAppointments, refreshKey]);

  useEffect(() => {
    if (!token || !editor || editor.customerMode !== 'customer') {
      setCustomerResults([]);
      return;
    }
    const requestId = ++customerSequence.current;
    const timer = window.setTimeout(() => {
      getCustomers(token, {
        page: 1,
        pageSize: 10,
        includeInactive: false,
        birthdayMonth: '',
        search: editor.customerSearch,
      })
        .then((result) => {
          if (customerSequence.current === requestId) setCustomerResults(result.items);
        })
        .catch(() => {
          if (customerSequence.current === requestId) setCustomerResults([]);
        });
    }, 250);
    return () => window.clearTimeout(timer);
  }, [editor?.customerMode, editor?.customerSearch, token]);

  const groupedAppointments = useMemo(() => {
    const groups = new Map<string, AppointmentSummary[]>();
    for (const appointment of appointments) {
      const group = groups.get(appointment.localAppointmentDate) ?? [];
      group.push(appointment);
      groups.set(appointment.localAppointmentDate, group);
    }
    for (const group of groups.values())
      group.sort((left, right) => left.localStartTime.localeCompare(right.localStartTime));
    return groups;
  }, [appointments]);

  const calendarDates = useMemo(() => {
    if (!filters.from || !filters.to) return [];
    const count = Math.min(31, Math.max(1, dayDifference(filters.from, filters.to) + 1));
    return Array.from({ length: count }, (_, index) => addDays(filters.from, index));
  }, [filters.from, filters.to]);

  function changeFilters(change: Partial<AppointmentFilters>) {
    setError(null);
    setFilters((current) => ({
      ...current,
      ...change,
      page: change.page ?? 1,
    }));
  }

  function changeFilterBranch(branchId: string) {
    setOptions(null);
    setAppointments([]);
    setFilters((current) => ({
      ...current,
      branchId,
      employeeId: '',
      from: '',
      to: '',
      page: 1,
    }));
  }

  function shiftRange(days: number) {
    changeFilters({
      from: addDays(filters.from, days),
      to: addDays(filters.to, days),
    });
  }

  function resetToToday() {
    const date = options?.todayLocalDate ?? browserTodayIso();
    changeFilters({ from: date, to: addDays(date, 6) });
  }

  async function openDetails(id: number) {
    if (!token) return;
    setIsDetailLoading(true);
    setError(null);
    try {
      setSelected(await getAppointment(token, id));
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to load appointment details')));
    } finally {
      setIsDetailLoading(false);
    }
  }

  function openNew(walkIn: boolean) {
    if (!options || !canManage) return;
    setSelected(null);
    setSlotResults([]);
    setEditorOptions(options);
    setEditor(createAppointmentDraft(filters.branchId, options.todayLocalDate, walkIn));
  }

  function openEdit(appointment: AppointmentDetails) {
    if (!canManage || isTerminal(appointment.status)) return;
    setSlotResults([]);
    setSelected(null);
    setEditorOptions(null);
    setEditor({
      id: appointment.id,
      branchId: String(appointment.branchId),
      customerMode: appointment.customerId ? 'customer' : 'guest',
      customerId: appointment.customerId === null ? '' : String(appointment.customerId),
      customerSearch: appointment.customerId ? appointment.customerDisplayName : '',
      guestName: appointment.guestName ?? '',
      guestMobile: appointment.guestMobileNormalized ?? '',
      source: appointment.source,
      date: appointment.localAppointmentDate,
      startTime: trimTime(appointment.localStartTime),
      notes: appointment.notes ?? '',
      customerNotes: appointment.customerNotes ?? '',
      services: [...appointment.services]
        .sort((left, right) => left.displayOrder - right.displayOrder)
        .map((line) => ({
          key: String(line.id),
          serviceId: String(line.serviceId),
          employeeId: String(
            line.employees.find((employee) => employee.isPrimary)?.employeeId ?? '',
          ),
          notes: line.notes ?? '',
        })),
      idempotencyKey: createAppointmentClientKey(),
      versionNumber: appointment.versionNumber,
    });
  }

  function updateDraft(change: Partial<AppointmentDraft>) {
    setEditor((current) => (current ? { ...current, ...change } : current));
  }

  function changeEditorBranch(branchId: string) {
    setEditorOptions(null);
    setEditor((current) =>
      current
        ? {
            ...current,
            branchId,
            date: '',
            services: current.services.map((service) => ({
              ...service,
              employeeId: '',
            })),
          }
        : current,
    );
    setSlotResults([]);
  }

  function changeVisitSource(source: 'ADMIN' | 'WALK_IN') {
    setEditor((current) => {
      if (!current) return current;
      if (source === 'ADMIN')
        return {
          ...current,
          source,
          customerMode: 'customer',
          guestName: '',
          guestMobile: '',
        };
      return {
        ...current,
        source,
        customerMode: current.customerId ? 'customer' : 'guest',
      };
    });
  }

  function updateService(key: string, change: Partial<AppointmentServiceDraft>) {
    setEditor((current) =>
      current
        ? {
            ...current,
            services: current.services.map((service) =>
              service.key === key ? { ...service, ...change } : service,
            ),
          }
        : current,
    );
    setSlotResults([]);
  }

  function removeService(key: string) {
    setEditor((current) => {
      if (!current || current.services.length <= 1) return current;
      return {
        ...current,
        services: current.services.filter((service) => service.key !== key),
      };
    });
    setSlotResults([]);
  }

  async function findSlots() {
    if (!token || !editor || editor.services.some((service) => !service.serviceId)) return;
    setIsSearchingSlots(true);
    setError(null);
    try {
      const result = await searchAvailableSlots(token, {
        branchId: editor.branchId,
        from: editor.date,
        to: addDays(editor.date, 6),
        services: editor.services.map((service) => ({
          serviceId: requireEntityId(service.serviceId, 'serviceId'),
          preferredEmployeeId: service.employeeId
            ? requireEntityId(service.employeeId, 'preferredEmployeeId')
            : null,
        })),
      });
      setSlotResults(result.slots);
      setSlotsTruncated(result.isTruncated);
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to find available slots')));
    } finally {
      setIsSearchingSlots(false);
    }
  }

  function selectSlot(slot: AppointmentAvailableSlot, combination: AppointmentSlotCombination) {
    if (!editor) return;
    const assignments = new Map(
      combination.assignments.map((assignment) => [assignment.serviceId, assignment]),
    );
    updateDraft({
      date: slot.date,
      startTime: trimTime(slot.localStartTime),
      services: editor.services.map((service) => ({
        ...service,
        employeeId: String(
          assignments.get(Number(service.serviceId))?.employeeId ?? service.employeeId,
        ),
      })),
    });
    setSlotResults([]);
  }

  async function saveAppointment(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token || !editor || !editorOptions || isSaving || isEditorOptionsLoading) return;
    const validationMessage = validateAppointmentDraft(editor);
    if (validationMessage) {
      setError(new ApiError(400, t('Appointment details required'), t(validationMessage)));
      return;
    }
    const guestMobileError = phoneLengthError(editor.guestMobile, editorOptions);
    if (editor.customerMode === 'guest' && guestMobileError) {
      setError(new ApiError(400, t('Invalid mobile number'), t(guestMobileError)));
      return;
    }

    const isGuestWalkIn = editor.source === 'WALK_IN' && editor.customerMode === 'guest';
    const payload: SaveAppointmentPayload = {
      branchId: requireEntityId(editor.branchId, 'branchId'),
      customerId: isGuestWalkIn ? null : requireEntityId(editor.customerId, 'customerId'),
      guestName: isGuestWalkIn ? editor.guestName.trim() : null,
      guestMobile: isGuestWalkIn ? editor.guestMobile.trim() || null : null,
      source: editor.source,
      localAppointmentDate: editor.date,
      localStartTime: editor.startTime,
      notes: editor.notes.trim() || null,
      customerNotes: editor.customerNotes.trim() || null,
      services: editor.services.map((service) => ({
        serviceId: requireEntityId(service.serviceId, 'serviceId'),
        notes: service.notes.trim() || null,
        employees: [
          {
            employeeId: requireEntityId(service.employeeId, 'employeeId'),
            isPrimary: true,
            roleCode: null,
            contributionMethod: editorOptions.defaultContributionMethod,
            contributionValue:
              editorOptions.defaultContributionMethod === 'PERCENTAGE' ? 100 : null,
          },
        ],
      })),
      idempotencyKey: editor.id ? null : editor.idempotencyKey,
      ...(editor.id ? { versionNumber: editor.versionNumber } : {}),
    };

    setIsSaving(true);
    setError(null);
    setNotice('');
    try {
      const saved = editor.id
        ? await updateAppointment(token, editor.id, payload)
        : await createAppointment(token, payload);
      setEditor(null);
      setEditorOptions(null);
      setSelected(saved);
      setNotice(t(editor.id ? 'Appointment updated.' : 'Appointment created.'));
      setRefreshKey((value) => value + 1);
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to save appointment')));
    } finally {
      setIsSaving(false);
    }
  }

  async function runLifecycle(action: LifecycleAction) {
    if (!token || !selected) return;
    const reason =
      action === 'cancel' || action === 'no-show'
        ? window.prompt(
            t(action === 'cancel' ? 'Enter cancellation reason' : 'Enter no-show reason'),
          )
        : null;
    if ((action === 'cancel' || action === 'no-show') && !reason?.trim()) return;

    setIsSaving(true);
    setError(null);
    try {
      const updated = await changeAppointmentLifecycle(
        token,
        selected.id,
        action,
        selected.versionNumber,
        reason?.trim() || null,
      );
      setSelected(updated);
      setNotice(t('Appointment status updated.'));
      setRefreshKey((value) => value + 1);
    } catch (requestError) {
      setError(asApiError(requestError, t('Unable to update appointment status')));
    } finally {
      setIsSaving(false);
    }
  }

  if (!session) return null;

  return (
    <AdminPage
      badge={`${totalCount} ${t('appointments')}`}
      breadcrumbs={[t('Salon operations')]}
      className="appointments-page"
      primaryAction={
        <ActionButton
          onClick={() => openNew(false)}
          disabled={!canManage || !options}
          leadingIcon="calendar"
        >
          {t('New appointment')}
        </ActionButton>
      }
      secondaryActions={
        options?.allowWalkIn ? (
          <ActionButton
            onClick={() => openNew(true)}
            disabled={!canManage}
            variant="secondary"
            leadingIcon="user"
          >
            {t('Quick walk-in')}
          </ActionButton>
        ) : undefined
      }
      subtitle={t('Schedule visits, manage walk-ins and keep employee time conflict-free.')}
      title={t('Appointments')}
    >
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Success')} message={notice} tone="success" />}

      <FilterBar summary={`${totalCount} ${t('appointments')}`}>
        <label>
          <span>{t('Branch')}</span>
          <SelectInput
            disabled={isOptionsLoading}
            value={filters.branchId}
            onChange={(event) => changeFilterBranch(event.target.value)}
          >
            {(options?.branches ?? []).map((branch) => (
              <option key={branch.id} value={branch.id}>
                {branch.name} ({branch.code})
              </option>
            ))}
          </SelectInput>
        </label>
        <label>
          <span>{t('From')}</span>
          <DateInput
            type="date"
            value={filters.from}
            onChange={(isoDate) => changeFilters({ from: isoDate })}
          />
        </label>
        <label>
          <span>{t('To')}</span>
          <DateInput
            type="date"
            value={filters.to}
            onChange={(isoDate) => changeFilters({ to: isoDate })}
          />
        </label>
        <label>
          <span>{t('Status')}</span>
          <SelectInput
            value={filters.status}
            onChange={(event) => changeFilters({ status: event.target.value })}
          >
            <option value="">{t('All statuses')}</option>
            {statuses.map((status) => (
              <option key={status} value={status}>
                {t(statusLabel(status))}
              </option>
            ))}
          </SelectInput>
        </label>
        <label>
          <span>{t('Employee')}</span>
          <SelectInput
            value={filters.employeeId}
            onChange={(event) => changeFilters({ employeeId: event.target.value })}
          >
            <option value="">{t('All employees')}</option>
            {(options?.employees ?? []).map((employee) => (
              <option key={employee.id} value={employee.id}>
                {localizedName(employee, locale)} ({employee.code})
              </option>
            ))}
          </SelectInput>
        </label>
        <TextInput
          aria-label={t('Search')}
          value={searchInput}
          onChange={(event) => setSearchInput(event.target.value)}
          placeholder={t('Appointment number, customer or mobile')}
        />
      </FilterBar>

      <div className="appointments-range-bar">
        <div className="appointments-range-actions">
          <ActionButton variant="ghost" onClick={() => shiftRange(-7)}>
            {t('Previous')}
          </ActionButton>
          <ActionButton variant="secondary" onClick={resetToToday}>
            {t('Today')}
          </ActionButton>
          <ActionButton variant="ghost" onClick={() => shiftRange(7)}>
            {t('Next')}
          </ActionButton>
        </div>
        <PageTabs label={t('View mode')}>
          <ActionButton
            aria-selected={view === 'calendar'}
            className={view === 'calendar' ? 'is-active' : ''}
            onClick={() => setView('calendar')}
            type="button"
          >
            <Icon name="calendar" size={17} /> {t('Calendar')}
          </ActionButton>
          <ActionButton
            aria-selected={view === 'list'}
            className={view === 'list' ? 'is-active' : ''}
            onClick={() => setView('list')}
            type="button"
          >
            <Icon name="reports" size={17} /> {t('List')}
          </ActionButton>
        </PageTabs>
      </div>

      {isLoading ? (
        <FormCard title={t('Loading appointments')}>
          <div className="appointments-loading">
            <span className="loader-ring" />
          </div>
        </FormCard>
      ) : view === 'calendar' ? (
        <CalendarWorkspace
          appointments={groupedAppointments}
          dates={calendarDates}
          locale={locale}
          onOpen={(id) => void openDetails(id)}
          t={t}
        />
      ) : (
        <AppointmentList
          appointments={appointments}
          locale={locale}
          onOpen={(id) => void openDetails(id)}
          t={t}
        />
      )}

      {!isLoading && view === 'list' && totalCount > 0 && (
        <AppointmentPagination
          onChange={(page) => changeFilters({ page })}
          page={filters.page}
          t={t}
          totalPages={totalPages}
        />
      )}

      {isDetailLoading && (
        <div className="appointment-overlay">
          <div className="appointment-modal appointment-modal--loading">
            <span className="loader-ring" />
          </div>
        </div>
      )}

      {selected && (
        <AppointmentDetailsPanel
          appointment={selected}
          canCancel={canCancel}
          canComplete={canComplete}
          canManage={canManage}
          locale={locale}
          onClose={() => setSelected(null)}
          onEdit={() => openEdit(selected)}
          onLifecycle={(action) => void runLifecycle(action)}
          saving={isSaving}
          t={t}
        />
      )}

      {editor &&
        (editorOptions ? (
          <AppointmentEditorView
            customerResults={customerResults}
            draft={editor}
            locale={locale}
            onAddService={() =>
              updateDraft({
                services: [...editor.services, createAppointmentServiceDraft()],
              })
            }
            onBranchChange={changeEditorBranch}
            onClose={() => {
              setEditor(null);
              setEditorOptions(null);
            }}
            onCustomerSelect={(customer) =>
              updateDraft({
                customerId: String(customer.id),
                customerSearch: `${customer.fullName} · ${customer.mobile}`,
              })
            }
            onFindSlots={() => void findSlots()}
            onRemoveService={removeService}
            onSelectSlot={selectSlot}
            onSourceChange={changeVisitSource}
            onSubmit={(event) => void saveAppointment(event)}
            onUpdate={updateDraft}
            onUpdateService={updateService}
            options={editorOptions}
            optionsLoading={isEditorOptionsLoading}
            saving={isSaving}
            searchingSlots={isSearchingSlots}
            slots={slotResults}
            slotsTruncated={slotsTruncated}
            t={t}
          />
        ) : (
          <div className="appointment-overlay">
            <div className="appointment-modal appointment-modal--loading">
              <span className="loader-ring" />
            </div>
          </div>
        ))}
    </AdminPage>
  );
}
function isTerminal(status: AppointmentStatus): boolean {
  return status === 'COMPLETED' || status === 'CANCELLED' || status === 'NO_SHOW';
}

function statusLabel(status: string): string {
  return status
    .replaceAll('_', ' ')
    .toLowerCase()
    .replace(/\b\w/g, (value) => value.toUpperCase());
}

function localizedName(value: { nameEnglish: string; nameArabic: string }, locale: string): string {
  return locale === 'ar' ? value.nameArabic : value.nameEnglish;
}

function trimTime(value: string): string {
  return value?.slice(0, 5) ?? '';
}

function dayDifference(from: string, to: string): number {
  return Math.round((Date.parse(`${to}T00:00:00Z`) - Date.parse(`${from}T00:00:00Z`)) / 86_400_000);
}

function asApiError(error: unknown, fallback: string): ApiError {
  return error instanceof ApiError ? error : new ApiError(0, fallback);
}

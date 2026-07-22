import {
  type FormEvent,
  useCallback,
  useEffect,
  useMemo,
  useRef,
  useState,
} from 'react';
import { useAuth } from '../../app/AuthProvider';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError } from '../../core/apiClient';
import { Button, Icon, InlineAlert, TextInput } from '../../shared/ui';
import { getCustomers } from '../customers/customersApi';
import type { CustomerSummary } from '../customers/customerTypes';
import {
  changeAppointmentLifecycle,
  createAppointment,
  getAppointment,
  getAppointmentEditorOptions,
  getAppointmentOptions,
  getAppointments,
  searchAvailableSlots,
  updateAppointment,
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
import './appointments.css';

type WorkspaceView = 'calendar' | 'list';
type CustomerMode = 'customer' | 'guest';
type LifecycleAction = 'confirm' | 'check-in' | 'start' | 'complete' | 'cancel' | 'no-show';
type Translate = (source: string, values?: Record<string, string | number>) => string;

interface ServiceDraft {
  key: string;
  serviceId: string;
  employeeId: string;
  notes: string;
}

interface AppointmentDraft {
  id: string;
  branchId: string;
  customerMode: CustomerMode;
  customerId: string;
  customerSearch: string;
  guestName: string;
  guestMobile: string;
  source: 'ADMIN' | 'WALK_IN';
  date: string;
  startTime: string;
  notes: string;
  customerNotes: string;
  services: ServiceDraft[];
  idempotencyKey: string;
  versionNumber: number;
}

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
  const now = new Date();
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
}

function addDays(value: string, days: number): string {
  if (!value) return '';
  const date = new Date(`${value}T00:00:00Z`);
  date.setUTCDate(date.getUTCDate() + days);
  return date.toISOString().slice(0, 10);
}

function randomKey(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  return `${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

function newServiceDraft(): ServiceDraft {
  return { key: randomKey(), serviceId: '', employeeId: '', notes: '' };
}

function emptyDraft(branchId: string, date: string, walkIn = false): AppointmentDraft {
  return {
    id: '',
    branchId,
    customerMode: walkIn ? 'guest' : 'customer',
    customerId: '',
    customerSearch: '',
    guestName: '',
    guestMobile: '',
    source: walkIn ? 'WALK_IN' : 'ADMIN',
    date,
    startTime: '09:00',
    notes: '',
    customerNotes: '',
    services: [newServiceDraft()],
    idempotencyKey: randomKey(),
    versionNumber: 0,
  };
}

export function AppointmentsPage() {
  const { session } = useAuth();
  const { t, locale } = useLocale();
  const token = session?.accessToken;
  const permissions = useMemo(() => new Set(session?.user.permissions ?? []), [session]);
  const canManage = permissions.has('appointments.manage') && permissions.has('appointments.assign_employee');
  const canComplete = permissions.has('appointments.complete');
  const canCancel = permissions.has('appointments.cancel');
  const defaultBranchId = session?.user.defaultBranchId ?? '';

  const [view, setView] = useState<WorkspaceView>('calendar');
  const [filters, setFilters] = useState<AppointmentFilters>({
    branchId: defaultBranchId,
    from: '',
    to: '',
    status: '',
    employeeId: '',
    source: '',
    search: '',
    page: 1,
    pageSize: 25,
  });
  const [searchInput, setSearchInput] = useState('');
  const [options, setOptions] = useState<AppointmentOptions | null>(null);
  const [editorOptions, setEditorOptions] = useState<AppointmentOptions | null>(null);
  const [appointments, setAppointments] = useState<AppointmentSummary[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(1);
  const [selected, setSelected] = useState<AppointmentDetails | null>(null);
  const [editor, setEditor] = useState<AppointmentDraft | null>(null);
  const [customerResults, setCustomerResults] = useState<CustomerSummary[]>([]);
  const [slotResults, setSlotResults] = useState<AppointmentAvailableSlot[]>([]);
  const [slotsTruncated, setSlotsTruncated] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [isOptionsLoading, setIsOptionsLoading] = useState(true);
  const [isEditorOptionsLoading, setIsEditorOptionsLoading] = useState(false);
  const [isDetailLoading, setIsDetailLoading] = useState(false);
  const [isSaving, setIsSaving] = useState(false);
  const [isSearchingSlots, setIsSearchingSlots] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const [notice, setNotice] = useState('');
  const [refreshKey, setRefreshKey] = useState(0);
  const listSequence = useRef(0);
  const optionSequence = useRef(0);
  const editorOptionSequence = useRef(0);
  const customerSequence = useRef(0);

  useEffect(() => {
    if (!defaultBranchId || filters.branchId) return;
    setFilters((current) => ({ ...current, branchId: defaultBranchId }));
  }, [defaultBranchId, filters.branchId]);

  useEffect(() => {
    if (!token || !filters.branchId) return;
    const requestId = ++optionSequence.current;
    setIsOptionsLoading(true);
    setError(null);
    getAppointmentOptions(token, filters.branchId)
      .then((result) => {
        if (optionSequence.current !== requestId) return;
        setOptions(result);
        setFilters((current) => {
          const from = current.from || result.todayLocalDate;
          return { ...current, from, to: current.to || addDays(from, 6) };
        });
      })
      .catch((requestError) => {
        if (optionSequence.current === requestId) {
          setError(asApiError(requestError, t('Unable to load appointment options')));
        }
      })
      .finally(() => {
        if (optionSequence.current === requestId) setIsOptionsLoading(false);
      });
  }, [filters.branchId, t, token]);

  useEffect(() => {
    if (!token || !editor?.branchId) {
      setEditorOptions(null);
      return;
    }
    const requestId = ++editorOptionSequence.current;
    setIsEditorOptionsLoading(true);
    setError(null);
    const request = editor.date
      ? getAppointmentEditorOptions(token, editor.branchId, editor.date)
      : getAppointmentOptions(token, editor.branchId);
    request
      .then((result) => {
        if (editorOptionSequence.current !== requestId) return;
        setEditorOptions(result);
        setEditor((current) => {
          if (!current || current.branchId !== editor.branchId) return current;
          const serviceIds = new Set(result.services.map((service) => service.id));
          const employeesById = new Map(result.employees.map((employee) => [employee.id, employee]));
          return {
            ...current,
            date: current.date || result.todayLocalDate,
            services: current.services.map((line) => {
              const serviceId = serviceIds.has(line.serviceId) ? line.serviceId : '';
              const employee = employeesById.get(line.employeeId);
              const employeeId = serviceId && employee?.serviceIds.includes(serviceId) ? line.employeeId : '';
              return { ...line, serviceId, employeeId };
            }),
          };
        });
        setSlotResults([]);
      })
      .catch((requestError) => {
        if (editorOptionSequence.current === requestId) {
          setEditorOptions(null);
          setError(asApiError(requestError, t('Unable to load appointment options')));
        }
      })
      .finally(() => {
        if (editorOptionSequence.current === requestId) setIsEditorOptionsLoading(false);
      });
  }, [editor?.branchId, editor?.date, t, token]);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setFilters((current) => ({ ...current, search: searchInput.trim(), page: 1 }));
    }, 250);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  const loadAppointments = useCallback(async () => {
    if (!token || !filters.branchId || !filters.from || !filters.to) return;
    const requestId = ++listSequence.current;
    setIsLoading(true);
    setError(null);
    try {
      const result = await getAppointments(token, filters);
      if (listSequence.current !== requestId) return;
      setAppointments(result.items);
      setTotalCount(result.totalCount);
      setTotalPages(Math.max(1, result.totalPages));
      if (filters.page > Math.max(1, result.totalPages)) {
        setFilters((current) => ({ ...current, page: Math.max(1, result.totalPages) }));
      }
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
  }, [filters, t, token]);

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
    for (const group of groups.values()) {
      group.sort((left, right) => left.localStartTime.localeCompare(right.localStartTime));
    }
    return groups;
  }, [appointments]);

  const calendarDates = useMemo(() => {
    if (!filters.from || !filters.to) return [];
    const count = Math.min(31, Math.max(1, dayDifference(filters.from, filters.to) + 1));
    return Array.from({ length: count }, (_, index) => addDays(filters.from, index));
  }, [filters.from, filters.to]);

  function changeFilters(change: Partial<AppointmentFilters>) {
    setError(null);
    setFilters((current) => ({ ...current, ...change, page: change.page ?? 1 }));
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
    changeFilters({ from: addDays(filters.from, days), to: addDays(filters.to, days) });
  }

  function resetToToday() {
    const date = options?.todayLocalDate ?? browserTodayIso();
    changeFilters({ from: date, to: addDays(date, 6) });
  }

  async function openDetails(id: string) {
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
    setEditor(emptyDraft(filters.branchId, options.todayLocalDate, walkIn));
  }

  function openEdit(appointment: AppointmentDetails) {
    if (!canManage || isTerminal(appointment.status)) return;
    setSlotResults([]);
    setSelected(null);
    setEditorOptions(null);
    setEditor({
      id: appointment.id,
      branchId: appointment.branchId,
      customerMode: appointment.customerId ? 'customer' : 'guest',
      customerId: appointment.customerId ?? '',
      customerSearch: appointment.customerId ? appointment.customerDisplayName : '',
      guestName: appointment.guestName ?? '',
      guestMobile: appointment.guestMobileNormalized ?? '',
      source: appointment.source === 'WALK_IN' ? 'WALK_IN' : 'ADMIN',
      date: appointment.localAppointmentDate,
      startTime: trimTime(appointment.localStartTime),
      notes: appointment.notes ?? '',
      customerNotes: appointment.customerNotes ?? '',
      services: [...appointment.services]
        .sort((left, right) => left.displayOrder - right.displayOrder)
        .map((line) => ({
          key: line.id,
          serviceId: line.serviceId,
          employeeId: line.employees.find((employee) => employee.isPrimary)?.employeeId ?? '',
          notes: line.notes ?? '',
        })),
      idempotencyKey: randomKey(),
      versionNumber: appointment.versionNumber,
    });
  }

  function updateDraft(change: Partial<AppointmentDraft>) {
    setEditor((current) => current ? { ...current, ...change } : current);
  }

  function changeEditorBranch(branchId: string) {
    setEditorOptions(null);
    setEditor((current) => current ? {
      ...current,
      branchId,
      date: '',
      services: current.services.map((service) => ({ ...service, employeeId: '' })),
    } : current);
    setSlotResults([]);
  }

  function changeVisitSource(source: 'ADMIN' | 'WALK_IN') {
    setEditor((current) => {
      if (!current) return current;
      if (source === 'ADMIN') {
        return {
          ...current,
          source,
          customerMode: 'customer',
          guestName: '',
          guestMobile: '',
        };
      }
      return {
        ...current,
        source,
        customerMode: current.customerId ? 'customer' : 'guest',
      };
    });
  }

  function updateService(key: string, change: Partial<ServiceDraft>) {
    setEditor((current) => current ? {
      ...current,
      services: current.services.map((service) => service.key === key ? { ...service, ...change } : service),
    } : current);
    setSlotResults([]);
  }

  function removeService(key: string) {
    setEditor((current) => {
      if (!current || current.services.length <= 1) return current;
      return { ...current, services: current.services.filter((service) => service.key !== key) };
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
          serviceId: service.serviceId,
          preferredEmployeeId: service.employeeId || null,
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
    const assignments = new Map(combination.assignments.map((assignment) => [assignment.serviceId, assignment]));
    updateDraft({
      date: slot.date,
      startTime: trimTime(slot.localStartTime),
      services: editor.services.map((service) => ({
        ...service,
        employeeId: assignments.get(service.serviceId)?.employeeId ?? service.employeeId,
      })),
    });
    setSlotResults([]);
  }

  async function saveAppointment(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!token || !editor || !editorOptions || isSaving || isEditorOptionsLoading) return;
    const validationMessage = validateDraft(editor);
    if (validationMessage) {
      setError(new ApiError(400, t('Appointment details required'), t(validationMessage)));
      return;
    }

    const isGuestWalkIn = editor.source === 'WALK_IN' && editor.customerMode === 'guest';
    const payload: SaveAppointmentPayload = {
      branchId: editor.branchId,
      customerId: isGuestWalkIn ? null : editor.customerId,
      guestName: isGuestWalkIn ? editor.guestName.trim() : null,
      guestMobile: isGuestWalkIn ? editor.guestMobile.trim() || null : null,
      source: editor.source,
      localAppointmentDate: editor.date,
      localStartTime: editor.startTime,
      notes: editor.notes.trim() || null,
      customerNotes: editor.customerNotes.trim() || null,
      services: editor.services.map((service) => ({
        serviceId: service.serviceId,
        notes: service.notes.trim() || null,
        employees: [{
          employeeId: service.employeeId,
          isPrimary: true,
          roleCode: null,
          contributionMethod: editorOptions.defaultContributionMethod,
          contributionValue: editorOptions.defaultContributionMethod === 'PERCENTAGE' ? 100 : null,
        }],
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
    const reason = action === 'cancel' || action === 'no-show'
      ? window.prompt(t(action === 'cancel' ? 'Enter cancellation reason' : 'Enter no-show reason'))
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
    <div className="dashboard-content appointments-page">
      <section className="appointments-hero">
        <div>
          <span className="eyebrow">{t('Salon operations')}</span>
          <h1>{t('Appointments')}</h1>
          <p>{t('Schedule visits, manage walk-ins and keep employee time conflict-free.')}</p>
        </div>
        <div className="appointments-hero__actions">
          <Button onClick={() => openNew(false)} disabled={!canManage || !options} leadingIcon="calendar">
            {t('New appointment')}
          </Button>
          {options?.allowWalkIn && (
            <Button onClick={() => openNew(true)} disabled={!canManage} variant="secondary" leadingIcon="user">
              {t('Quick walk-in')}
            </Button>
          )}
        </div>
      </section>

      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Success')} message={notice} tone="success" />}

      <section className="panel appointments-toolbar" aria-label={t('Appointment filters')}>
        <label>
          <span>{t('Branch')}</span>
          <select
            disabled={isOptionsLoading}
            value={filters.branchId}
            onChange={(event) => changeFilterBranch(event.target.value)}
          >
            {(options?.branches ?? []).map((branch) => (
              <option key={branch.id} value={branch.id}>{branch.name} ({branch.code})</option>
            ))}
          </select>
        </label>
        <label><span>{t('From')}</span><input type="date" value={filters.from} onChange={(event) => changeFilters({ from: event.target.value })} /></label>
        <label><span>{t('To')}</span><input type="date" value={filters.to} onChange={(event) => changeFilters({ to: event.target.value })} /></label>
        <label>
          <span>{t('Status')}</span>
          <select value={filters.status} onChange={(event) => changeFilters({ status: event.target.value })}>
            <option value="">{t('All statuses')}</option>
            {statuses.map((status) => <option key={status} value={status}>{t(statusLabel(status))}</option>)}
          </select>
        </label>
        <label>
          <span>{t('Employee')}</span>
          <select value={filters.employeeId} onChange={(event) => changeFilters({ employeeId: event.target.value })}>
            <option value="">{t('All employees')}</option>
            {(options?.employees ?? []).map((employee) => (
              <option key={employee.id} value={employee.id}>{localizedName(employee, locale)} ({employee.code})</option>
            ))}
          </select>
        </label>
        <div className="appointments-search">
          <span>{t('Search')}</span>
          <TextInput value={searchInput} onChange={(event) => setSearchInput(event.target.value)} placeholder={t('Appointment number, customer or mobile')} />
        </div>
      </section>

      <section className="appointments-viewbar">
        <div className="appointments-range-actions">
          <Button variant="ghost" onClick={() => shiftRange(-7)}>{t('Previous')}</Button>
          <Button variant="secondary" onClick={resetToToday}>{t('Today')}</Button>
          <Button variant="ghost" onClick={() => shiftRange(7)}>{t('Next')}</Button>
        </div>
        <div className="appointments-view-toggle" role="group" aria-label={t('View mode')}>
          <button className={view === 'calendar' ? 'is-active' : ''} onClick={() => setView('calendar')} type="button"><Icon name="calendar" size={17} /> {t('Calendar')}</button>
          <button className={view === 'list' ? 'is-active' : ''} onClick={() => setView('list')} type="button"><Icon name="reports" size={17} /> {t('List')}</button>
        </div>
        <span className="appointments-count">{totalCount} {t('appointments')}</span>
      </section>

      {isLoading ? (
        <section className="panel appointments-loading"><span className="loader-ring" /><p>{t('Loading appointments')}</p></section>
      ) : view === 'calendar' ? (
        <CalendarWorkspace appointments={groupedAppointments} dates={calendarDates} locale={locale} onOpen={(id) => void openDetails(id)} t={t} />
      ) : (
        <AppointmentList appointments={appointments} locale={locale} onOpen={(id) => void openDetails(id)} t={t} />
      )}

      {!isLoading && totalCount > 0 && (
        <Pagination page={filters.page} totalPages={totalPages} onChange={(page) => changeFilters({ page })} t={t} />
      )}

      {isDetailLoading && <div className="appointment-overlay"><div className="appointment-modal appointment-modal--loading"><span className="loader-ring" /></div></div>}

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

      {editor && (
        editorOptions ? (
          <AppointmentEditor
            customerResults={customerResults}
            draft={editor}
            locale={locale}
            onAddService={() => updateDraft({ services: [...editor.services, newServiceDraft()] })}
            onBranchChange={changeEditorBranch}
            onClose={() => { setEditor(null); setEditorOptions(null); }}
            onCustomerSelect={(customer) => updateDraft({ customerId: customer.id, customerSearch: `${customer.fullName} · ${customer.mobile}` })}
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
          <div className="appointment-overlay"><div className="appointment-modal appointment-modal--loading"><span className="loader-ring" /></div></div>
        )
      )}
    </div>
  );
}

function CalendarWorkspace({ appointments, dates, locale, onOpen, t }: {
  appointments: Map<string, AppointmentSummary[]>;
  dates: string[];
  locale: string;
  onOpen: (id: string) => void;
  t: Translate;
}) {
  return (
    <section className="appointments-calendar" aria-label={t('Appointment calendar')}>
      {dates.map((date) => {
        const items = appointments.get(date) ?? [];
        return (
          <article className="appointments-day panel" key={date}>
            <header><div><strong>{formatWeekday(date, locale)}</strong><span>{formatDate(date, locale)}</span></div><small>{items.length}</small></header>
            <div className="appointments-day__body">
              {items.length ? items.map((appointment) => (
                <button className={`appointment-card status-${statusClass(appointment.status)}`} key={appointment.id} onClick={() => onOpen(appointment.id)} type="button">
                  <span className="appointment-card__time">{trimTime(appointment.localStartTime)}</span>
                  <strong>{appointment.customerDisplayName}</strong>
                  <small>{appointment.serviceCount} {t('services')} · {appointment.employeeNames.join(', ') || t('Unassigned')}</small>
                  <span>{t(statusLabel(appointment.status))}</span>
                </button>
              )) : <div className="appointments-day__empty">{t('No appointments')}</div>}
            </div>
          </article>
        );
      })}
    </section>
  );
}

function AppointmentList({ appointments, locale, onOpen, t }: {
  appointments: AppointmentSummary[];
  locale: string;
  onOpen: (id: string) => void;
  t: Translate;
}) {
  return (
    <section className="panel appointments-list-panel">
      {appointments.length ? (
        <div className="appointments-table" role="table">
          <div className="appointments-table__head" role="row">
            <span>{t('Time')}</span><span>{t('Customer')}</span><span>{t('Services')}</span><span>{t('Employees')}</span><span>{t('Status')}</span><span>{t('Action')}</span>
          </div>
          {appointments.map((appointment) => (
            <article className="appointments-table__row" key={appointment.id} role="row">
              <span><strong>{formatDate(appointment.localAppointmentDate, locale)}</strong><small>{trimTime(appointment.localStartTime)}–{trimTime(appointment.localEndTime)}</small></span>
              <span><strong>{appointment.customerDisplayName}</strong><small>{appointment.customerMobile || appointment.appointmentNumber}</small></span>
              <span>{appointment.serviceCount}</span>
              <span>{appointment.employeeNames.join(', ') || t('Unassigned')}</span>
              <span><span className={`appointment-status status-${statusClass(appointment.status)}`}>{t(statusLabel(appointment.status))}</span></span>
              <span><button onClick={() => onOpen(appointment.id)} type="button">{t('Open')}</button></span>
            </article>
          ))}
        </div>
      ) : (
        <div className="appointments-empty"><Icon name="calendar" size={34} /><strong>{t('No appointments found')}</strong><p>{t('Change the filters or create a new appointment.')}</p></div>
      )}
    </section>
  );
}

function Pagination({ page, totalPages, onChange, t }: {
  page: number;
  totalPages: number;
  onChange: (page: number) => void;
  t: Translate;
}) {
  return (
    <nav className="appointments-viewbar appointments-pagination" aria-label={t('Appointment pages')}>
      <Button variant="secondary" disabled={page <= 1} onClick={() => onChange(page - 1)}>{t('Previous')}</Button>
      <span>{t('Page')} {page} / {totalPages}</span>
      <Button variant="secondary" disabled={page >= totalPages} onClick={() => onChange(page + 1)}>{t('Next')}</Button>
    </nav>
  );
}

function AppointmentDetailsPanel({ appointment, canCancel, canComplete, canManage, locale, onClose, onEdit, onLifecycle, saving, t }: {
  appointment: AppointmentDetails;
  canCancel: boolean;
  canComplete: boolean;
  canManage: boolean;
  locale: string;
  onClose: () => void;
  onEdit: () => void;
  onLifecycle: (action: LifecycleAction) => void;
  saving: boolean;
  t: Translate;
}) {
  const actions = lifecycleActions(appointment.status, canManage, canComplete, canCancel);
  const notes = [
    { label: t('Internal notes'), value: appointment.notes },
    { label: t('Customer notes'), value: appointment.customerNotes },
    { label: t('Cancellation reason'), value: appointment.cancellationReason },
    { label: t('No-show reason'), value: appointment.noShowReason },
  ].filter((item) => Boolean(item.value));

  return (
    <div className="appointment-overlay" role="presentation" onMouseDown={(event) => event.target === event.currentTarget && onClose()}>
      <section className="appointment-modal appointment-details" role="dialog" aria-modal="true" aria-label={t('Appointment details')}>
        <header className="appointment-modal__header">
          <div><span className="eyebrow">{appointment.appointmentNumber}</span><h2>{appointment.customerDisplayName}</h2><p>{formatDate(appointment.localAppointmentDate, locale)} · {trimTime(appointment.localStartTime)}–{trimTime(appointment.localEndTime)} · {appointment.branchName}</p></div>
          <button aria-label={t('Close')} onClick={onClose} type="button"><Icon name="close" size={20} /></button>
        </header>
        <div className="appointment-detail-grid">
          <div><small>{t('Status')}</small><strong className={`appointment-status status-${statusClass(appointment.status)}`}>{t(statusLabel(appointment.status))}</strong></div>
          <div><small>{t('Source')}</small><strong>{t(sourceLabel(appointment.source))}</strong></div>
          <div><small>{t('Contact')}</small><strong>{appointment.customerMobile || appointment.guestMobileNormalized || '—'}</strong></div>
          <div><small>{t('Timezone')}</small><strong>{appointment.timeZoneId}</strong></div>
        </div>
        <section className="appointment-detail-section">
          <h3>{t('Services and employees')}</h3>
          {appointment.services.map((service) => (
            <article className="appointment-service-summary" key={service.id}>
              <div><strong>{locale === 'ar' ? service.serviceNameArabic : service.serviceNameEnglish}</strong><small>{service.durationMinutes} {t('minutes')} · {service.unitPrice}</small></div>
              <span>{service.employees.map((employee) => locale === 'ar' ? employee.employeeNameArabic : employee.employeeNameEnglish).join(', ')}</span>
            </article>
          ))}
        </section>
        {notes.length > 0 && (
          <section className="appointment-detail-section">
            <h3>{t('Notes')}</h3>
            <div className="appointment-note-list">
              {notes.map((note) => <div key={note.label}><small>{note.label}</small><p>{note.value}</p></div>)}
            </div>
          </section>
        )}
        <section className="appointment-detail-section">
          <h3>{t('Status history')}</h3>
          <div className="appointment-timeline">
            {appointment.statusHistory.map((item) => (
              <div key={item.id}><span /><div><strong>{t(statusLabel(item.toStatus))}</strong><small>{formatDateTime(item.changedAtUtc, locale, appointment.timeZoneId)}{item.reason ? ` · ${item.reason}` : ''}</small></div></div>
            ))}
          </div>
        </section>
        <footer className="appointment-modal__footer">
          {canManage && !isTerminal(appointment.status) && <Button variant="secondary" onClick={onEdit} disabled={saving}>{t('Edit appointment')}</Button>}
          <div className="appointment-lifecycle-actions">
            {actions.map((action) => <Button key={action} variant={action === 'cancel' || action === 'no-show' ? 'ghost' : 'primary'} onClick={() => onLifecycle(action)} disabled={saving}>{t(lifecycleLabel(action))}</Button>)}
          </div>
        </footer>
      </section>
    </div>
  );
}

function AppointmentEditor({ customerResults, draft, locale, onAddService, onBranchChange, onClose, onCustomerSelect, onFindSlots, onRemoveService, onSelectSlot, onSourceChange, onSubmit, onUpdate, onUpdateService, options, optionsLoading, saving, searchingSlots, slots, slotsTruncated, t }: {
  customerResults: CustomerSummary[];
  draft: AppointmentDraft;
  locale: string;
  onAddService: () => void;
  onBranchChange: (branchId: string) => void;
  onClose: () => void;
  onCustomerSelect: (customer: CustomerSummary) => void;
  onFindSlots: () => void;
  onRemoveService: (key: string) => void;
  onSelectSlot: (slot: AppointmentAvailableSlot, combination: AppointmentSlotCombination) => void;
  onSourceChange: (source: 'ADMIN' | 'WALK_IN') => void;
  onSubmit: (event: FormEvent<HTMLFormElement>) => void;
  onUpdate: (change: Partial<AppointmentDraft>) => void;
  onUpdateService: (key: string, change: Partial<ServiceDraft>) => void;
  options: AppointmentOptions;
  optionsLoading: boolean;
  saving: boolean;
  searchingSlots: boolean;
  slots: AppointmentAvailableSlot[];
  slotsTruncated: boolean;
  t: Translate;
}) {
  const selectedServiceIds = new Set(draft.services.map((service) => service.serviceId).filter(Boolean));
  const canUseGuest = draft.source === 'WALK_IN';

  return (
    <div className="appointment-overlay" role="presentation" onMouseDown={(event) => event.target === event.currentTarget && onClose()}>
      <form className="appointment-modal appointment-editor" onSubmit={onSubmit} role="dialog" aria-modal="true">
        <header className="appointment-modal__header">
          <div><span className="eyebrow">{t(draft.id ? 'Update visit' : draft.source === 'WALK_IN' ? 'Immediate visit' : 'New booking')}</span><h2>{t(draft.id ? 'Edit appointment' : draft.source === 'WALK_IN' ? 'Quick walk-in' : 'Create appointment')}</h2></div>
          <button aria-label={t('Close')} onClick={onClose} type="button"><Icon name="close" size={20} /></button>
        </header>
        <div className="appointment-editor__body">
          <section className="appointment-editor-section">
            <h3>{t('Visit details')}</h3>
            <div className="appointment-form-grid">
              <label><span>{t('Branch')}</span><select value={draft.branchId} disabled={optionsLoading} onChange={(event) => onBranchChange(event.target.value)}>{options.branches.filter((branch) => branch.canManage).map((branch) => <option key={branch.id} value={branch.id}>{branch.name}</option>)}</select></label>
              <label><span>{t('Date')}</span><input type="date" min={draft.id ? undefined : options.todayLocalDate} value={draft.date} onChange={(event) => onUpdate({ date: event.target.value })} /></label>
              <label><span>{t('Start time')}</span><input type="time" step={options.slotIntervalMinutes * 60} value={draft.startTime} onChange={(event) => onUpdate({ startTime: event.target.value })} /></label>
              <label><span>{t('Visit type')}</span><select value={draft.source} onChange={(event) => onSourceChange(event.target.value === 'WALK_IN' ? 'WALK_IN' : 'ADMIN')}><option value="ADMIN">{t('Scheduled')}</option>{options.allowWalkIn && <option value="WALK_IN">{t('Walk-in')}</option>}</select></label>
            </div>
          </section>

          <section className="appointment-editor-section">
            <div className="appointment-section-heading">
              <h3>{t('Customer')}</h3>
              <div className="customer-mode-toggle">
                <button type="button" className={draft.customerMode === 'customer' ? 'is-active' : ''} onClick={() => onUpdate({ customerMode: 'customer', guestName: '', guestMobile: '' })}>{t('Saved customer')}</button>
                {canUseGuest && <button type="button" className={draft.customerMode === 'guest' ? 'is-active' : ''} onClick={() => onUpdate({ customerMode: 'guest', customerId: '', customerSearch: '' })}>{t('Guest')}</button>}
              </div>
            </div>
            {draft.customerMode === 'customer' ? (
              <div className="appointment-customer-search">
                <TextInput value={draft.customerSearch} onChange={(event) => onUpdate({ customerSearch: event.target.value, customerId: '' })} placeholder={t('Search customer name, code or mobile')} />
                {draft.customerSearch && !draft.customerId && customerResults.length > 0 && <div className="appointment-customer-results">{customerResults.map((customer) => <button key={customer.id} onClick={() => onCustomerSelect(customer)} type="button"><strong>{customer.fullName}</strong><small>{customer.code} · {customer.mobile}</small></button>)}</div>}
              </div>
            ) : (
              <div className="appointment-form-grid"><label><span>{t('Guest name')}</span><input value={draft.guestName} maxLength={160} onChange={(event) => onUpdate({ guestName: event.target.value })} /></label><label><span>{t('Guest mobile')}</span><input value={draft.guestMobile} maxLength={30} onChange={(event) => onUpdate({ guestMobile: event.target.value })} /></label></div>
            )}
          </section>

          <section className="appointment-editor-section">
            <div className="appointment-section-heading"><h3>{t('Services')}</h3><Button type="button" variant="ghost" onClick={onAddService} disabled={draft.services.length >= 10 || optionsLoading}>+ {t('Add service')}</Button></div>
            <div className="appointment-service-editor-list">
              {draft.services.map((line, index) => {
                const service = options.services.find((item) => item.id === line.serviceId);
                const employees = options.employees.filter((employee) => line.serviceId && employee.serviceIds.includes(line.serviceId));
                return (
                  <article className="appointment-service-editor" key={line.key}>
                    <span className="appointment-service-index">{index + 1}</span>
                    <label><span>{t('Service')}</span><select required disabled={optionsLoading} value={line.serviceId} onChange={(event) => onUpdateService(line.key, { serviceId: event.target.value, employeeId: '' })}><option value="">{t('Select service')}</option>{options.services.map((item) => <option disabled={selectedServiceIds.has(item.id) && item.id !== line.serviceId} key={item.id} value={item.id}>{localizedName(item, locale)} · {item.durationMinutes} {t('min')} · {item.effectivePrice}</option>)}</select></label>
                    <label><span>{t('Primary employee')}</span><select required disabled={!line.serviceId || optionsLoading} value={line.employeeId} onChange={(event) => onUpdateService(line.key, { employeeId: event.target.value })}><option value="">{t('Any available employee')}</option>{employees.map((employee) => <option key={employee.id} value={employee.id}>{localizedName(employee, locale)} ({employee.code})</option>)}</select></label>
                    <label><span>{t('Service notes')}</span><input value={line.notes} maxLength={1000} onChange={(event) => onUpdateService(line.key, { notes: event.target.value })} /></label>
                    <div className="appointment-service-meta"><small>{service ? `${service.durationMinutes} ${t('minutes')} · ${service.effectivePrice}` : t('Select a service')}</small>{draft.services.length > 1 && <button type="button" onClick={() => onRemoveService(line.key)}>{t('Remove')}</button>}</div>
                  </article>
                );
              })}
            </div>
            <Button type="button" variant="secondary" onClick={onFindSlots} isLoading={searchingSlots} disabled={optionsLoading || draft.services.some((service) => !service.serviceId)} leadingIcon="calendar">{t('Find available slots')}</Button>
          </section>

          {slots.length > 0 && <section className="appointment-editor-section appointment-slot-results"><div className="appointment-section-heading"><h3>{t('Available slots')}</h3>{slotsTruncated && <small>{t('Results were limited. Narrow the date range.')}</small>}</div>{slots.slice(0, 40).map((slot) => <article key={`${slot.date}-${slot.localStartTime}`}><strong>{formatDate(slot.date, locale)} · {trimTime(slot.localStartTime)}</strong><div>{slot.combinations.slice(0, 4).map((combination, index) => <button key={`${combination.endAtUtc}-${index}`} type="button" onClick={() => onSelectSlot(slot, combination)}><span>{trimTime(slot.localStartTime)}–{trimTime(combination.localEndTime)}</span><small>{combination.assignments.map((assignment) => locale === 'ar' ? assignment.employeeNameArabic : assignment.employeeNameEnglish).join(' → ')}</small></button>)}</div></article>)}</section>}

          <section className="appointment-editor-section"><h3>{t('Notes')}</h3><div className="appointment-form-grid"><label><span>{t('Internal notes')}</span><textarea value={draft.notes} maxLength={2000} onChange={(event) => onUpdate({ notes: event.target.value })} /></label><label><span>{t('Customer notes')}</span><textarea value={draft.customerNotes} maxLength={1000} onChange={(event) => onUpdate({ customerNotes: event.target.value })} /></label></div></section>
        </div>
        <footer className="appointment-modal__footer"><Button type="button" variant="ghost" onClick={onClose} disabled={saving}>{t('Cancel')}</Button><Button type="submit" isLoading={saving} disabled={optionsLoading}>{t(draft.id ? 'Save changes' : draft.source === 'WALK_IN' ? 'Create walk-in' : 'Book appointment')}</Button></footer>
      </form>
    </div>
  );
}

function validateDraft(draft: AppointmentDraft): string | null {
  if (!draft.branchId || !draft.date || !draft.startTime) return 'Branch, date and start time are required.';
  if (draft.source !== 'WALK_IN' && draft.customerMode !== 'customer') return 'Scheduled appointments require a saved customer.';
  if (draft.customerMode === 'customer' && !draft.customerId) return 'Select a saved customer.';
  if (draft.customerMode === 'guest' && !draft.guestName.trim()) return 'Guest name is required.';
  if (!draft.services.length || draft.services.some((service) => !service.serviceId || !service.employeeId)) return 'Select every service and its primary employee.';
  if (new Set(draft.services.map((service) => service.serviceId)).size !== draft.services.length) return 'The same service cannot be added twice.';
  return null;
}

function lifecycleActions(status: AppointmentStatus, canManage: boolean, canComplete: boolean, canCancel: boolean): LifecycleAction[] {
  const actions: LifecycleAction[] = [];
  if (canManage && status === 'BOOKED') actions.push('confirm');
  if (canManage && (status === 'BOOKED' || status === 'CONFIRMED')) actions.push('check-in');
  if (canManage && status === 'CHECKED_IN') actions.push('start');
  if (canComplete && status === 'IN_SERVICE') actions.push('complete');
  if (canCancel && !isTerminal(status)) actions.push('cancel');
  if (canCancel && (status === 'BOOKED' || status === 'CONFIRMED')) actions.push('no-show');
  return actions;
}

function isTerminal(status: AppointmentStatus): boolean {
  return status === 'COMPLETED' || status === 'CANCELLED' || status === 'NO_SHOW';
}

function statusClass(status: string): string {
  return status.toLowerCase().replaceAll('_', '-');
}

function statusLabel(status: string): string {
  return status.replaceAll('_', ' ').toLowerCase().replace(/\b\w/g, (value) => value.toUpperCase());
}

function sourceLabel(source: string): string {
  return source.replaceAll('_', ' ').toLowerCase().replace(/\b\w/g, (value) => value.toUpperCase());
}

function lifecycleLabel(action: LifecycleAction): string {
  return ({
    confirm: 'Confirm',
    'check-in': 'Check in',
    start: 'Start service',
    complete: 'Complete',
    cancel: 'Cancel appointment',
    'no-show': 'Mark no-show',
  })[action];
}

function localizedName(value: { nameEnglish: string; nameArabic: string }, locale: string): string {
  return locale === 'ar' ? value.nameArabic : value.nameEnglish;
}

function trimTime(value: string): string {
  return value?.slice(0, 5) ?? '';
}

function formatDate(value: string, locale: string): string {
  const date = new Date(`${value}T00:00:00`);
  return Number.isNaN(date.getTime()) ? value : new Intl.DateTimeFormat(locale === 'ar' ? 'ar' : 'en', { day: '2-digit', month: 'short', year: 'numeric' }).format(date);
}

function formatWeekday(value: string, locale: string): string {
  const date = new Date(`${value}T00:00:00`);
  return new Intl.DateTimeFormat(locale === 'ar' ? 'ar' : 'en', { weekday: 'short' }).format(date);
}

function formatDateTime(value: string, locale: string, timeZone: string): string {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  try {
    return new Intl.DateTimeFormat(locale === 'ar' ? 'ar' : 'en', { dateStyle: 'medium', timeStyle: 'short', timeZone }).format(date);
  } catch {
    return date.toLocaleString();
  }
}

function dayDifference(from: string, to: string): number {
  return Math.round((Date.parse(`${to}T00:00:00Z`) - Date.parse(`${from}T00:00:00Z`)) / 86_400_000);
}

function asApiError(error: unknown, fallback: string): ApiError {
  return error instanceof ApiError ? error : new ApiError(0, fallback);
}

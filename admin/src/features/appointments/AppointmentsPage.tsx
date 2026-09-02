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
import {
  AdminPage,
  FilterBar,
  FormCard,
  IndexCell,
  IndexRow,
  IndexTable,
  PageTabs,
  SaveBar,
  StatusBadge,
  type StatusTone,
} from '../../shared/AdminSystem';
import { Icon, InlineAlert, TextInput,
  InputControl,
  ActionButton,
  SelectInput,
  TextAreaInput
} from '../../shared/ui';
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

type Translate = ReturnType<typeof useLocale>['t'];
type ViewMode = 'calendar' | 'list';

interface ServiceDraft {
  key: string;
  serviceId: string;
  employeeId: string;
  notes: string;
}

interface AppointmentDraft {
  id: string;
  branchId: string;
  customerMode: 'customer' | 'guest';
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
  'BOOKED', 'CONFIRMED', 'CHECKED_IN', 'IN_SERVICE', 'COMPLETED', 'CANCELLED', 'NO_SHOW',
];

function randomKey(): string {
  return typeof crypto !== 'undefined' && 'randomUUID' in crypto
    ? crypto.randomUUID()
    : `${Date.now()}-${Math.random().toString(36).slice(2)}`;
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
    startTime: '10:00',
    notes: '',
    customerNotes: '',
    services: [newServiceDraft()],
    idempotencyKey: randomKey(),
    versionNumber: 0,
  };
}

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
      setFilters((current) => ({ ...current, search: searchInput.trim(), page: 1 }));
    }, 250);
    return () => window.clearTimeout(timer);
  }, [searchInput]);

  useEffect(() => () => {
    listSequence.current += 1;
    customerSequence.current += 1;
    optionsSequence.current += 1;
    editorOptionsSequence.current += 1;
  }, []);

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
          employeeId: result.employees.some((employee) => employee.id === current.employeeId) ? current.employeeId : '',
        }));
      })
      .catch((requestError) => {
        if (optionsSequence.current === requestId) setError(asApiError(requestError, t('Unable to load appointment options')));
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
        setEditor((current) => current ? {
          ...current,
          date: current.date || result.todayLocalDate,
        } : current);
      })
      .catch((requestError) => {
        if (editorOptionsSequence.current === requestId) setError(asApiError(requestError, t('Unable to load appointment editor options')));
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
      const result = await getAppointments(token, filters);
      if (listSequence.current !== requestId) return;
      const lastPage = Math.max(1, result.totalPages);
      if (filters.page > lastPage) {
        setFilters((current) => ({ ...current, page: lastPage }));
        return;
      }
      setAppointments(result.items);
      setTotalCount(result.totalCount);
      setTotalPages(result.totalPages);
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
    for (const group of groups.values()) group.sort((left, right) => left.localStartTime.localeCompare(right.localStartTime));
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
    setFilters((current) => ({ ...current, branchId, employeeId: '', from: '', to: '', page: 1 }));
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
      if (source === 'ADMIN') return { ...current, source, customerMode: 'customer', guestName: '', guestMobile: '' };
      return { ...current, source, customerMode: current.customerId ? 'customer' : 'guest' };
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
        services: editor.services.map((service) => ({ serviceId: service.serviceId, preferredEmployeeId: service.employeeId || null })),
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
      const updated = await changeAppointmentLifecycle(token, selected.id, action, selected.versionNumber, reason?.trim() || null);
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
      primaryAction={<ActionButton onClick={() => openNew(false)} disabled={!canManage || !options} leadingIcon="calendar">{t('New appointment')}</ActionButton>}
      secondaryActions={options?.allowWalkIn ? <ActionButton onClick={() => openNew(true)} disabled={!canManage} variant="secondary" leadingIcon="user">{t('Quick walk-in')}</ActionButton> : undefined}
      subtitle={t('Schedule visits, manage walk-ins and keep employee time conflict-free.')}
      title={t('Appointments')}
    >
      {error && <InlineAlert title={t(error.title)} message={t(error.message)} />}
      {notice && <InlineAlert title={t('Success')} message={notice} tone="success" />}

      <FilterBar summary={`${totalCount} ${t('appointments')}`}>
        <label><span>{t('Branch')}</span><SelectInput disabled={isOptionsLoading} value={filters.branchId} onChange={(event) => changeFilterBranch(event.target.value)}>{(options?.branches ?? []).map((branch) => <option key={branch.id} value={branch.id}>{branch.name} ({branch.code})</option>)}</SelectInput></label>
        <label><span>{t('From')}</span><InputControl type="date" value={filters.from} onChange={(event) => changeFilters({ from: event.target.value })} /></label>
        <label><span>{t('To')}</span><InputControl type="date" value={filters.to} onChange={(event) => changeFilters({ to: event.target.value })} /></label>
        <label><span>{t('Status')}</span><SelectInput value={filters.status} onChange={(event) => changeFilters({ status: event.target.value })}><option value="">{t('All statuses')}</option>{statuses.map((status) => <option key={status} value={status}>{t(statusLabel(status))}</option>)}</SelectInput></label>
        <label><span>{t('Employee')}</span><SelectInput value={filters.employeeId} onChange={(event) => changeFilters({ employeeId: event.target.value })}><option value="">{t('All employees')}</option>{(options?.employees ?? []).map((employee) => <option key={employee.id} value={employee.id}>{localizedName(employee, locale)} ({employee.code})</option>)}</SelectInput></label>
        <TextInput aria-label={t('Search')} value={searchInput} onChange={(event) => setSearchInput(event.target.value)} placeholder={t('Appointment number, customer or mobile')} />
      </FilterBar>

      <div className="appointments-range-bar">
        <div className="appointments-range-actions"><ActionButton variant="ghost" onClick={() => shiftRange(-7)}>{t('Previous')}</ActionButton><ActionButton variant="secondary" onClick={resetToToday}>{t('Today')}</ActionButton><ActionButton variant="ghost" onClick={() => shiftRange(7)}>{t('Next')}</ActionButton></div>
        <PageTabs label={t('View mode')}>
          <ActionButton aria-selected={view === 'calendar'} className={view === 'calendar' ? 'is-active' : ''} onClick={() => setView('calendar')} type="button"><Icon name="calendar" size={17} /> {t('Calendar')}</ActionButton>
          <ActionButton aria-selected={view === 'list'} className={view === 'list' ? 'is-active' : ''} onClick={() => setView('list')} type="button"><Icon name="reports" size={17} /> {t('List')}</ActionButton>
        </PageTabs>
      </div>

      {isLoading ? (
        <FormCard title={t('Loading appointments')}><div className="appointments-loading"><span className="loader-ring" /></div></FormCard>
      ) : view === 'calendar' ? (
        <CalendarWorkspace appointments={groupedAppointments} dates={calendarDates} locale={locale} onOpen={(id) => void openDetails(id)} t={t} />
      ) : (
        <AppointmentList appointments={appointments} locale={locale} onOpen={(id) => void openDetails(id)} t={t} />
      )}

      {!isLoading && totalCount > 0 && <Pagination page={filters.page} totalPages={totalPages} onChange={(page) => changeFilters({ page })} t={t} />}

      {isDetailLoading && <div className="appointment-overlay"><div className="appointment-modal appointment-modal--loading"><span className="loader-ring" /></div></div>}

      {selected && (
        <AppointmentDetailsPanel appointment={selected} canCancel={canCancel} canComplete={canComplete} canManage={canManage} locale={locale} onClose={() => setSelected(null)} onEdit={() => openEdit(selected)} onLifecycle={(action) => void runLifecycle(action)} saving={isSaving} t={t} />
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
        ) : <div className="appointment-overlay"><div className="appointment-modal appointment-modal--loading"><span className="loader-ring" /></div></div>
      )}
    </AdminPage>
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
    <section className={`appointments-calendar${appointments.size === 0 ? ' is-empty' : ''}`} aria-label={t('Appointment calendar')}>
      {dates.map((date) => {
        const items = appointments.get(date) ?? [];
        return (
          <article className="appointments-day" key={date}>
            <header><div><strong>{formatWeekday(date, locale)}</strong><span>{formatDate(date, locale)}</span></div><small>{items.length}</small></header>
            <div className="appointments-day__body">
              {items.length ? items.map((appointment) => (
                <ActionButton className={`appointment-card status-${statusClass(appointment.status)}`} key={appointment.id} onClick={() => onOpen(appointment.id)} type="button">
                  <span className="appointment-card__time">{trimTime(appointment.localStartTime)}</span>
                  <strong>{appointment.customerDisplayName}</strong>
                  <small>{appointment.serviceCount} {t('services')} · {appointment.employeeNames.join(', ') || t('Unassigned')}</small>
                  <StatusBadge tone={appointmentTone(appointment.status)}>{t(statusLabel(appointment.status))}</StatusBadge>
                </ActionButton>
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
    <IndexTable
      ariaLabel={t('Appointments')}
      columns="minmax(155px, .8fr) minmax(220px, 1.15fr) 90px minmax(180px, 1fr) 110px 80px"
      empty={<div><Icon name="calendar" size={34} /><strong>{t('No appointments found')}</strong><p>{t('Change the filters or create a new appointment.')}</p></div>}
      headers={[t('Time'), t('Customer'), t('Services'), t('Employees'), t('Status'), t('Action')]}
    >
      {appointments.map((appointment) => (
        <IndexRow key={appointment.id} onClick={() => onOpen(appointment.id)}>
          <IndexCell><strong>{formatDate(appointment.localAppointmentDate, locale)}</strong><small>{trimTime(appointment.localStartTime)}–{trimTime(appointment.localEndTime)}</small></IndexCell>
          <IndexCell><strong>{appointment.customerDisplayName}</strong><small>{appointment.customerMobile || appointment.appointmentNumber}</small></IndexCell>
          <IndexCell className="is-numeric">{appointment.serviceCount}</IndexCell>
          <IndexCell>{appointment.employeeNames.join(', ') || t('Unassigned')}</IndexCell>
          <IndexCell><StatusBadge tone={appointmentTone(appointment.status)}>{t(statusLabel(appointment.status))}</StatusBadge></IndexCell>
          <IndexCell className="resource-index__actions"><ActionButton onClick={(event) => { event.stopPropagation(); onOpen(appointment.id); }} type="button">{t('Open')}</ActionButton></IndexCell>
        </IndexRow>
      ))}
    </IndexTable>
  );
}

function Pagination({ page, totalPages, onChange, t }: { page: number; totalPages: number; onChange: (page: number) => void; t: Translate }) {
  return (
    <nav className="resource-index__pagination" aria-label={t('Appointment pages')}>
      <ActionButton variant="secondary" disabled={page <= 1} onClick={() => onChange(page - 1)}>{t('Previous')}</ActionButton>
      <span>{t('Page')} {page} / {totalPages}</span>
      <ActionButton variant="secondary" disabled={page >= totalPages} onClick={() => onChange(page + 1)}>{t('Next')}</ActionButton>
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
        <header className="appointment-modal__header"><div><span className="eyebrow">{appointment.appointmentNumber}</span><h2>{appointment.customerDisplayName}</h2><p>{formatDate(appointment.localAppointmentDate, locale)} · {trimTime(appointment.localStartTime)}–{trimTime(appointment.localEndTime)} · {appointment.branchName}</p></div><ActionButton aria-label={t('Close')} onClick={onClose} type="button"><Icon name="close" size={20} /></ActionButton></header>
        <div className="appointment-detail-grid">
          <div><small>{t('Status')}</small><StatusBadge tone={appointmentTone(appointment.status)}>{t(statusLabel(appointment.status))}</StatusBadge></div>
          <div><small>{t('Source')}</small><strong>{t(sourceLabel(appointment.source))}</strong></div>
          <div><small>{t('Contact')}</small><strong>{appointment.customerMobile || appointment.guestMobileNormalized || '—'}</strong></div>
          <div><small>{t('Timezone')}</small><strong>{appointment.timeZoneId}</strong></div>
        </div>
        <FormCard title={t('Services and employees')}>
          <div className="appointment-service-summary-list">{appointment.services.map((service) => <article className="appointment-service-summary" key={service.id}><div><strong>{locale === 'ar' ? service.serviceNameArabic : service.serviceNameEnglish}</strong><small>{service.durationMinutes} {t('minutes')} · {service.unitPrice}</small></div><span>{service.employees.map((employee) => locale === 'ar' ? employee.employeeNameArabic : employee.employeeNameEnglish).join(', ')}</span></article>)}</div>
        </FormCard>
        {notes.length > 0 && <FormCard title={t('Notes')}><div className="appointment-note-list">{notes.map((note) => <div key={note.label}><small>{note.label}</small><p>{note.value}</p></div>)}</div></FormCard>}
        <FormCard title={t('Status history')}><div className="appointment-timeline">{appointment.statusHistory.map((item) => <div key={item.id}><span /><div><strong>{t(statusLabel(item.toStatus))}</strong><small>{formatDateTime(item.changedAtUtc, locale, appointment.timeZoneId)}{item.reason ? ` · ${item.reason}` : ''}</small></div></div>)}</div></FormCard>
        <footer className="appointment-modal__footer">
          {canManage && !isTerminal(appointment.status) && <ActionButton variant="secondary" onClick={onEdit} disabled={saving}>{t('Edit appointment')}</ActionButton>}
          <div className="appointment-lifecycle-actions">{actions.map((action) => <ActionButton key={action} variant={action === 'cancel' || action === 'no-show' ? 'ghost' : 'primary'} onClick={() => onLifecycle(action)} disabled={saving}>{t(lifecycleLabel(action))}</ActionButton>)}</div>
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
        <header className="appointment-modal__header"><div><span className="eyebrow">{t(draft.id ? 'Update visit' : draft.source === 'WALK_IN' ? 'Immediate visit' : 'New booking')}</span><h2>{t(draft.id ? 'Edit appointment' : draft.source === 'WALK_IN' ? 'Quick walk-in' : 'Create appointment')}</h2></div><ActionButton aria-label={t('Close')} onClick={onClose} type="button"><Icon name="close" size={20} /></ActionButton></header>
        <div className="appointment-editor__body">
          <FormCard title={t('Visit details')}>
            <div className="appointment-form-grid">
              <label><span>{t('Branch')}</span><SelectInput value={draft.branchId} disabled={optionsLoading} onChange={(event) => onBranchChange(event.target.value)}>{options.branches.filter((branch) => branch.canManage).map((branch) => <option key={branch.id} value={branch.id}>{branch.name}</option>)}</SelectInput></label>
              <label><span>{t('Date')}</span><InputControl type="date" min={draft.id ? undefined : options.todayLocalDate} value={draft.date} onChange={(event) => onUpdate({ date: event.target.value })} /></label>
              <label><span>{t('Start time')}</span><InputControl type="time" step={options.slotIntervalMinutes * 60} value={draft.startTime} onChange={(event) => onUpdate({ startTime: event.target.value })} /></label>
              <label><span>{t('Visit type')}</span><SelectInput value={draft.source} onChange={(event) => onSourceChange(event.target.value === 'WALK_IN' ? 'WALK_IN' : 'ADMIN')}><option value="ADMIN">{t('Scheduled')}</option>{options.allowWalkIn && <option value="WALK_IN">{t('Walk-in')}</option>}</SelectInput></label>
            </div>
          </FormCard>

          <FormCard title={t('Customer')}>
            <div className="customer-mode-toggle">
              <ActionButton type="button" className={draft.customerMode === 'customer' ? 'is-active' : ''} onClick={() => onUpdate({ customerMode: 'customer', guestName: '', guestMobile: '' })}>{t('Saved customer')}</ActionButton>
              {canUseGuest && <ActionButton type="button" className={draft.customerMode === 'guest' ? 'is-active' : ''} onClick={() => onUpdate({ customerMode: 'guest', customerId: '', customerSearch: '' })}>{t('Guest')}</ActionButton>}
            </div>
            {draft.customerMode === 'customer' ? (
              <div className="appointment-customer-search"><TextInput value={draft.customerSearch} onChange={(event) => onUpdate({ customerSearch: event.target.value, customerId: '' })} placeholder={t('Search customer name, code or mobile')} />{draft.customerSearch && !draft.customerId && customerResults.length > 0 && <div className="appointment-customer-results">{customerResults.map((customer) => <ActionButton key={customer.id} onClick={() => onCustomerSelect(customer)} type="button"><strong>{customer.fullName}</strong><small>{customer.code} · {customer.mobile}</small></ActionButton>)}</div>}</div>
            ) : (
              <div className="appointment-form-grid"><label><span>{t('Guest name')}</span><InputControl value={draft.guestName} maxLength={160} onChange={(event) => onUpdate({ guestName: event.target.value })} /></label><label><span>{t('Guest mobile')}</span><InputControl value={draft.guestMobile} maxLength={30} onChange={(event) => onUpdate({ guestMobile: event.target.value })} /></label></div>
            )}
          </FormCard>

          <FormCard title={t('Services')} description={t('Select services and primary employees for this visit.')}>
            <div className="inventory-form-actions"><ActionButton type="button" variant="ghost" onClick={onAddService} disabled={draft.services.length >= 10 || optionsLoading}>+ {t('Add service')}</ActionButton></div>
            <div className="appointment-service-editor-list">
              {draft.services.map((line, index) => {
                const service = options.services.find((item) => item.id === line.serviceId);
                const employees = options.employees.filter((employee) => line.serviceId && employee.serviceIds.includes(line.serviceId));
                return (
                  <article className="appointment-service-editor" key={line.key}>
                    <span className="appointment-service-index">{index + 1}</span>
                    <label><span>{t('Service')}</span><SelectInput required disabled={optionsLoading} value={line.serviceId} onChange={(event) => onUpdateService(line.key, { serviceId: event.target.value, employeeId: '' })}><option value="">{t('Select service')}</option>{options.services.map((item) => <option disabled={selectedServiceIds.has(item.id) && item.id !== line.serviceId} key={item.id} value={item.id}>{localizedName(item, locale)} · {item.durationMinutes} {t('min')} · {item.effectivePrice}</option>)}</SelectInput></label>
                    <label><span>{t('Primary employee')}</span><SelectInput required disabled={!line.serviceId || optionsLoading} value={line.employeeId} onChange={(event) => onUpdateService(line.key, { employeeId: event.target.value })}><option value="">{t('Any available employee')}</option>{employees.map((employee) => <option key={employee.id} value={employee.id}>{localizedName(employee, locale)} ({employee.code})</option>)}</SelectInput></label>
                    <label><span>{t('Service notes')}</span><InputControl value={line.notes} maxLength={1000} onChange={(event) => onUpdateService(line.key, { notes: event.target.value })} /></label>
                    <div className="appointment-service-meta"><small>{service ? `${service.durationMinutes} ${t('minutes')} · ${service.effectivePrice}` : t('Select a service')}</small>{draft.services.length > 1 && <ActionButton type="button" onClick={() => onRemoveService(line.key)}>{t('Remove')}</ActionButton>}</div>
                  </article>
                );
              })}
            </div>
            <ActionButton type="button" variant="secondary" onClick={onFindSlots} isLoading={searchingSlots} disabled={optionsLoading || draft.services.some((service) => !service.serviceId)} leadingIcon="calendar">{t('Find available slots')}</ActionButton>
          </FormCard>

          {slots.length > 0 && <FormCard title={t('Available slots')} description={slotsTruncated ? t('Results were limited. Narrow the date range.') : undefined}><div className="appointment-slot-results">{slots.slice(0, 40).map((slot) => <article key={`${slot.date}-${slot.localStartTime}`}><strong>{formatDate(slot.date, locale)} · {trimTime(slot.localStartTime)}</strong><div>{slot.combinations.slice(0, 4).map((combination, index) => <ActionButton key={`${combination.endAtUtc}-${index}`} type="button" onClick={() => onSelectSlot(slot, combination)}><span>{trimTime(slot.localStartTime)}–{trimTime(combination.localEndTime)}</span><small>{combination.assignments.map((assignment) => locale === 'ar' ? assignment.employeeNameArabic : assignment.employeeNameEnglish).join(' → ')}</small></ActionButton>)}</div></article>)}</div></FormCard>}

          <FormCard title={t('Notes')}><div className="appointment-form-grid"><label><span>{t('Internal notes')}</span><TextAreaInput value={draft.notes} maxLength={2000} onChange={(event) => onUpdate({ notes: event.target.value })} /></label><label><span>{t('Customer notes')}</span><TextAreaInput value={draft.customerNotes} maxLength={1000} onChange={(event) => onUpdate({ customerNotes: event.target.value })} /></label></div></FormCard>
        </div>
        <SaveBar
          message={t(draft.id ? 'Save appointment changes.' : draft.source === 'WALK_IN' ? 'Create this walk-in visit.' : 'Book this appointment.')}
          primaryAction={<ActionButton type="submit" isLoading={saving} disabled={optionsLoading}>{t(draft.id ? 'Save changes' : draft.source === 'WALK_IN' ? 'Create walk-in' : 'Book appointment')}</ActionButton>}
          secondaryActions={<ActionButton type="button" variant="secondary" onClick={onClose} disabled={saving}>{t('Cancel')}</ActionButton>}
        />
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

function appointmentTone(status: string): StatusTone {
  if (status === 'COMPLETED') return 'success';
  if (status === 'CANCELLED' || status === 'NO_SHOW') return 'critical';
  if (status === 'CHECKED_IN' || status === 'IN_SERVICE') return 'warning';
  if (status === 'CONFIRMED') return 'info';
  return 'neutral';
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

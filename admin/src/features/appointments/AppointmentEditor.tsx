import type { FormEvent } from 'react';
import { FormCard, SaveBar } from '../../shared/AdminSystem';
import {
  ActionButton,
  Icon,
  InputControl,
  SelectInput,
  TextAreaInput,
  TextInput,
} from '../../shared/ui';
import type { CustomerSummary } from '../customers/customerTypes';
import { normalizePhoneInput, phoneLengthError } from '../../shared/phone';
import type { AppointmentDraft, AppointmentServiceDraft } from './appointmentDraft';
import type {
  AppointmentAvailableSlot,
  AppointmentOptions,
  AppointmentSlotCombination,
  AppointmentSource,
} from './appointmentTypes';

type Translate = (key: string) => string;

interface AppointmentEditorProps {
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
  onUpdateService: (key: string, change: Partial<AppointmentServiceDraft>) => void;
  options: AppointmentOptions;
  optionsLoading: boolean;
  saving: boolean;
  searchingSlots: boolean;
  slots: AppointmentAvailableSlot[];
  slotsTruncated: boolean;
  t: Translate;
}

export function AppointmentEditor({
  customerResults,
  draft,
  locale,
  onAddService,
  onBranchChange,
  onClose,
  onCustomerSelect,
  onFindSlots,
  onRemoveService,
  onSelectSlot,
  onSourceChange,
  onSubmit,
  onUpdate,
  onUpdateService,
  options,
  optionsLoading,
  saving,
  searchingSlots,
  slots,
  slotsTruncated,
  t,
}: AppointmentEditorProps) {
  const selectedServiceIds = new Set(
    draft.services.map((service) => service.serviceId).filter(Boolean),
  );
  const canUseGuest = draft.source === 'WALK_IN';
  const heading = draft.id
    ? 'Edit appointment'
    : draft.source === 'WALK_IN'
      ? 'Quick walk-in'
      : 'Create appointment';
  const eyebrow = draft.id
    ? 'Update visit'
    : draft.source === 'WALK_IN'
      ? 'Immediate visit'
      : 'New booking';

  return (
    <div
      className="appointment-overlay"
      onMouseDown={(event) => {
        if (!saving && event.target === event.currentTarget) onClose();
      }}
      role="presentation"
    >
      <form
        aria-busy={saving}
        aria-modal="true"
        className="appointment-modal appointment-editor"
        onSubmit={onSubmit}
        role="dialog"
      >
        <header className="appointment-modal__header">
          <div>
            <span className="eyebrow">{t(eyebrow)}</span>
            <h2>{t(heading)}</h2>
          </div>
          <ActionButton aria-label={t('Close')} disabled={saving} onClick={onClose} type="button">
            <Icon name="close" size={20} />
          </ActionButton>
        </header>

        <div className="appointment-editor__body">
          <VisitDetails
            draft={draft}
            onBranchChange={onBranchChange}
            onSourceChange={onSourceChange}
            onUpdate={onUpdate}
            options={options}
            optionsLoading={optionsLoading}
            t={t}
          />
          <CustomerSection
            canUseGuest={canUseGuest}
            customerResults={customerResults}
            draft={draft}
            onCustomerSelect={onCustomerSelect}
            onUpdate={onUpdate}
            options={options}
            t={t}
          />
          <ServicesSection
            draft={draft}
            locale={locale}
            onAddService={onAddService}
            onFindSlots={onFindSlots}
            onRemoveService={onRemoveService}
            onUpdateService={onUpdateService}
            options={options}
            optionsLoading={optionsLoading}
            searchingSlots={searchingSlots}
            selectedServiceIds={selectedServiceIds}
            t={t}
          />
          <AvailableSlots
            locale={locale}
            onSelect={onSelectSlot}
            slots={slots}
            truncated={slotsTruncated}
            t={t}
          />
          <FormCard title={t('Notes')}>
            <div className="appointment-form-grid">
              <label>
                <span>{t('Internal notes')}</span>
                <TextAreaInput
                  maxLength={2000}
                  onChange={(event) => onUpdate({ notes: event.target.value })}
                  value={draft.notes}
                />
              </label>
              <label>
                <span>{t('Customer notes')}</span>
                <TextAreaInput
                  maxLength={1000}
                  onChange={(event) => onUpdate({ customerNotes: event.target.value })}
                  value={draft.customerNotes}
                />
              </label>
            </div>
          </FormCard>
        </div>

        <SaveBar
          message={t(
            draft.id
              ? 'Save appointment changes.'
              : draft.source === 'WALK_IN'
                ? 'Create this walk-in visit.'
                : 'Book this appointment.',
          )}
          primaryAction={
            <ActionButton disabled={optionsLoading || saving} isLoading={saving} type="submit">
              {t(
                draft.id
                  ? 'Save changes'
                  : draft.source === 'WALK_IN'
                    ? 'Create walk-in'
                    : 'Book appointment',
              )}
            </ActionButton>
          }
          secondaryActions={
            <ActionButton disabled={saving} onClick={onClose} type="button" variant="secondary">
              {t('Cancel')}
            </ActionButton>
          }
        />
      </form>
    </div>
  );
}

function VisitDetails({
  draft,
  onBranchChange,
  onSourceChange,
  onUpdate,
  options,
  optionsLoading,
  t,
}: Pick<
  AppointmentEditorProps,
  'draft' | 'onBranchChange' | 'onSourceChange' | 'onUpdate' | 'options' | 'optionsLoading' | 't'
>) {
  return (
    <FormCard title={t('Visit details')}>
      <div className="appointment-form-grid">
        <label>
          <span>{t('Branch')}</span>
          <SelectInput
            disabled={optionsLoading}
            onChange={(event) => onBranchChange(event.target.value)}
            value={draft.branchId}
          >
            {options.branches
              .filter((branch) => branch.canManage)
              .map((branch) => (
                <option key={branch.id} value={branch.id}>
                  {branch.name}
                </option>
              ))}
          </SelectInput>
        </label>
        <label>
          <span>{t('Date')}</span>
          <InputControl
            min={draft.id ? undefined : options.todayLocalDate}
            onChange={(event) => onUpdate({ date: event.target.value })}
            type="date"
            value={draft.date}
          />
        </label>
        <label>
          <span>{t('Start time')}</span>
          <InputControl
            onChange={(event) => onUpdate({ startTime: event.target.value })}
            step={options.slotIntervalMinutes * 60}
            type="time"
            value={draft.startTime}
          />
        </label>
        {draft.id ? (
          <label>
            <span>{t('Booking source')}</span>
            <InputControl disabled value={t(sourceLabel(draft.source))} />
            <small>{t('Booking source is preserved after the appointment is created.')}</small>
          </label>
        ) : (
          <label>
            <span>{t('Visit type')}</span>
            <SelectInput
              disabled={optionsLoading}
              onChange={(event) =>
                onSourceChange(event.target.value === 'WALK_IN' ? 'WALK_IN' : 'ADMIN')
              }
              value={draft.source}
            >
              <option value="ADMIN">{t('Scheduled')}</option>
              {options.allowWalkIn && <option value="WALK_IN">{t('Walk-in')}</option>}
            </SelectInput>
          </label>
        )}
      </div>
    </FormCard>
  );
}

function CustomerSection({
  canUseGuest,
  customerResults,
  draft,
  onCustomerSelect,
  onUpdate,
  options,
  t,
}: Pick<
  AppointmentEditorProps,
  'customerResults' | 'draft' | 'onCustomerSelect' | 'onUpdate' | 'options' | 't'
> & { canUseGuest: boolean }) {
  return (
    <FormCard title={t('Customer')}>
      <div className="customer-mode-toggle">
        <ActionButton
          className={draft.customerMode === 'customer' ? 'is-active' : ''}
          onClick={() => onUpdate({ customerMode: 'customer', guestName: '', guestMobile: '' })}
          type="button"
        >
          {t('Saved customer')}
        </ActionButton>
        {canUseGuest && (
          <ActionButton
            className={draft.customerMode === 'guest' ? 'is-active' : ''}
            onClick={() => onUpdate({ customerMode: 'guest', customerId: '', customerSearch: '' })}
            type="button"
          >
            {t('Guest')}
          </ActionButton>
        )}
      </div>
      {draft.customerMode === 'customer' ? (
        <div className="appointment-customer-search">
          <TextInput
            onChange={(event) => onUpdate({ customerSearch: event.target.value, customerId: '' })}
            placeholder={t('Search customer name, code or mobile')}
            value={draft.customerSearch}
          />
          {draft.customerSearch && !draft.customerId && customerResults.length > 0 && (
            <div className="appointment-customer-results">
              {customerResults.map((customer) => (
                <ActionButton
                  key={customer.id}
                  onClick={() => onCustomerSelect(customer)}
                  type="button"
                >
                  <strong>{customer.fullName}</strong>
                  <small>
                    {customer.code} · {customer.mobile}
                  </small>
                </ActionButton>
              ))}
            </div>
          )}
        </div>
      ) : (
        <div className="appointment-form-grid">
          <label>
            <span>{t('Guest name')}</span>
            <InputControl
              maxLength={160}
              onChange={(event) => onUpdate({ guestName: event.target.value })}
              value={draft.guestName}
            />
          </label>
          <label>
            <span>{t('Guest mobile')}</span>
            {phoneLengthError(draft.guestMobile, options) && <small>{t(phoneLengthError(draft.guestMobile, options) ?? '')}</small>}
            <InputControl
              inputMode="numeric"
              maxLength={options.phoneMaxLength ?? 30}
              pattern="[0-9]*"
              onChange={(event) => onUpdate({ guestMobile: normalizePhoneInput(event.target.value, options) })}
              value={draft.guestMobile}
            />
          </label>
        </div>
      )}
    </FormCard>
  );
}

function ServicesSection({
  draft,
  locale,
  onAddService,
  onFindSlots,
  onRemoveService,
  onUpdateService,
  options,
  optionsLoading,
  searchingSlots,
  selectedServiceIds,
  t,
}: Pick<
  AppointmentEditorProps,
  | 'draft'
  | 'locale'
  | 'onAddService'
  | 'onFindSlots'
  | 'onRemoveService'
  | 'onUpdateService'
  | 'options'
  | 'optionsLoading'
  | 'searchingSlots'
  | 't'
> & { selectedServiceIds: Set<string> }) {
  return (
    <FormCard
      description={t('Select services and primary employees for this visit.')}
      title={t('Services')}
    >
      <div className="inventory-form-actions">
        <ActionButton
          disabled={draft.services.length >= 10 || optionsLoading}
          onClick={onAddService}
          type="button"
          variant="ghost"
        >
          + {t('Add service')}
        </ActionButton>
      </div>
      <div className="appointment-service-editor-list">
        {draft.services.map((line, index) => {
          const serviceId = Number(line.serviceId);
          const service = options.services.find((item) => item.id === serviceId);
          const employees = options.employees.filter(
            (employee) => line.serviceId && employee.serviceIds.includes(serviceId),
          );
          return (
            <article className="appointment-service-editor" key={line.key}>
              <span className="appointment-service-index">{index + 1}</span>
              <label>
                <span>{t('Service')}</span>
                <SelectInput
                  disabled={optionsLoading}
                  onChange={(event) =>
                    onUpdateService(line.key, { serviceId: event.target.value, employeeId: '' })
                  }
                  required
                  value={line.serviceId}
                >
                  <option value="">{t('Select service')}</option>
                  {options.services.map((item) => (
                    <option
                      disabled={selectedServiceIds.has(String(item.id)) && item.id !== serviceId}
                      key={item.id}
                      value={item.id}
                    >
                      {localizedName({ nameEnglish: item.categoryNameEnglish, nameArabic: item.categoryNameArabic }, locale)} ·{' '}
                      {localizedName(item, locale)} · {item.durationMinutes} {t('min')} ·{' '}
                      {item.effectivePrice}
                    </option>
                  ))}
                </SelectInput>
              </label>
              <label>
                <span>{t('Primary employee')}</span>
                <SelectInput
                  disabled={!line.serviceId || optionsLoading}
                  onChange={(event) =>
                    onUpdateService(line.key, { employeeId: event.target.value })
                  }
                  required
                  value={line.employeeId}
                >
                  <option value="">{t('Select employee')}</option>
                  {employees.map((employee) => (
                    <option key={employee.id} value={employee.id}>
                      {localizedName(employee, locale)} ({employee.code})
                    </option>
                  ))}
                </SelectInput>
              </label>
              <label>
                <span>{t('Service notes')}</span>
                <InputControl
                  maxLength={1000}
                  onChange={(event) => onUpdateService(line.key, { notes: event.target.value })}
                  value={line.notes}
                />
              </label>
              <div className="appointment-service-meta">
                <small>
                  {service
                    ? `${service.durationMinutes} ${t('minutes')} · ${service.effectivePrice}`
                    : t('Select a service')}
                </small>
                {draft.services.length > 1 && (
                  <ActionButton onClick={() => onRemoveService(line.key)} type="button">
                    {t('Remove')}
                  </ActionButton>
                )}
              </div>
            </article>
          );
        })}
      </div>
      <ActionButton
        disabled={optionsLoading || draft.services.some((service) => !service.serviceId)}
        isLoading={searchingSlots}
        leadingIcon="calendar"
        onClick={onFindSlots}
        type="button"
        variant="secondary"
      >
        {t('Find available slots')}
      </ActionButton>
    </FormCard>
  );
}

function AvailableSlots({
  locale,
  onSelect,
  slots,
  truncated,
  t,
}: Pick<AppointmentEditorProps, 'locale' | 'slots' | 't'> & {
  onSelect: AppointmentEditorProps['onSelectSlot'];
  truncated: boolean;
}) {
  if (slots.length === 0) return null;
  return (
    <FormCard
      description={truncated ? t('Results were limited. Narrow the date range.') : undefined}
      title={t('Available slots')}
    >
      <div className="appointment-slot-results">
        {slots.slice(0, 40).map((slot) => (
          <article key={`${slot.date}-${slot.localStartTime}`}>
            <strong>
              {formatDate(slot.date, locale)} · {trimTime(slot.localStartTime)}
            </strong>
            <div>
              {slot.combinations.slice(0, 4).map((combination, index) => (
                <ActionButton
                  key={`${combination.endAtUtc}-${index}`}
                  onClick={() => onSelect(slot, combination)}
                  type="button"
                >
                  <span>
                    {trimTime(slot.localStartTime)}–{trimTime(combination.localEndTime)}
                  </span>
                  <small>
                    {combination.assignments
                      .map((assignment) =>
                        locale === 'ar'
                          ? assignment.employeeNameArabic
                          : assignment.employeeNameEnglish,
                      )
                      .join(' → ')}
                  </small>
                </ActionButton>
              ))}
            </div>
          </article>
        ))}
      </div>
    </FormCard>
  );
}

function sourceLabel(source: AppointmentSource): string {
  switch (source) {
    case 'WALK_IN':
      return 'Walk-in';
    case 'CUSTOMER_APP':
      return 'Customer app';
    case 'ONLINE_BOOKING':
      return 'Online booking';
    default:
      return 'Scheduled';
  }
}

function localizedName(value: { nameEnglish: string; nameArabic: string }, locale: string): string {
  return locale === 'ar' ? value.nameArabic : value.nameEnglish;
}

function trimTime(value: string): string {
  return value?.slice(0, 5) ?? '';
}

function formatDate(value: string, locale: string): string {
  const date = new Date(`${value}T00:00:00`);
  return Number.isNaN(date.getTime())
    ? value
    : new Intl.DateTimeFormat(locale === 'ar' ? 'ar' : 'en', {
        day: '2-digit',
        month: 'short',
        year: 'numeric',
      }).format(date);
}

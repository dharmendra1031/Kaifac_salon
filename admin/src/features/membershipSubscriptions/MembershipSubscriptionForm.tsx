import { formatDate } from '../../../../shared/dateFormat';
import { DateInput } from '../../../../shared/DateInput';
import { useEffect, useMemo, useRef, useState } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { ApiError, getFieldError } from '../../core/apiClient';
import { Field, Icon, InlineAlert, TextInput, ActionButton, SelectInput } from '../../shared/ui';
import {
  createMembershipSubscription,
  renewMembershipSubscription,
  searchMembershipSubscriptionCustomers,
} from './membershipSubscriptionsApi';
import {
  addDays,
  emptyMembershipSubscriptionDraft,
  getEffectivePrice,
  getExpiryDate,
  getSelectedPlan,
  renewalMembershipSubscriptionDraft,
  type MembershipSubscription,
  type MembershipSubscriptionCustomerOption,
  type MembershipSubscriptionDraft,
  type MembershipSubscriptionOptions,
} from './membershipSubscriptionTypes';

interface MembershipSubscriptionFormProps {
  token: string;
  options: MembershipSubscriptionOptions;
  value: MembershipSubscription | null;
  onClose: () => void;
  onSaved: (value: MembershipSubscription) => void;
}

export function MembershipSubscriptionForm({
  token,
  options,
  value,
  onClose,
  onSaved,
}: MembershipSubscriptionFormProps) {
  const { t } = useLocale();
  const [draft, setDraft] = useState<MembershipSubscriptionDraft>(() =>
    value
      ? renewalMembershipSubscriptionDraft(value, options)
      : emptyMembershipSubscriptionDraft(options),
  );
  const [customerSearch, setCustomerSearch] = useState('');
  const [customerResults, setCustomerResults] = useState<MembershipSubscriptionCustomerOption[]>(
    [],
  );
  const [isSearchingCustomers, setIsSearchingCustomers] = useState(false);
  const [customerSearchError, setCustomerSearchError] = useState<ApiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [error, setError] = useState<ApiError | null>(null);
  const submitLock = useRef(false);
  const searchSequence = useRef(0);
  const isRenewal = value !== null;

  const manageableBranches = useMemo(() => {
    const renewalPlanBranchIds = value
      ? new Set(
          options.plans
            .find((plan) => plan.id === value.membershipPlanId)
            ?.branches.map((branch) => branch.branchId) ?? [],
        )
      : null;

    return options.branches.filter(
      (branch) =>
        branch.isActive &&
        branch.canManage &&
        (renewalPlanBranchIds === null || renewalPlanBranchIds.has(branch.id)),
    );
  }, [options.branches, options.plans, value]);
  const availablePlans = useMemo(
    () =>
      options.plans.filter(
        (plan) =>
          (!value || plan.id === value.membershipPlanId) &&
          plan.branches.some((branch) => branch.branchId === Number(draft.purchaseBranchId)),
      ),
    [draft.purchaseBranchId, options.plans, value],
  );
  const selectedPlan = getSelectedPlan(draft, options);
  const effectivePrice = getEffectivePrice(draft, options);
  const expiryDate = getExpiryDate(draft, options);
  const minimumStartDate = value
    ? maxDate(options.todayLocalDate, addDays(value.expiryDate, 1))
    : options.todayLocalDate;
  const canSubmit =
    draft.customer !== null &&
    draft.purchaseBranchId !== '' &&
    draft.membershipPlanId !== '' &&
    draft.startDate >= minimumStartDate &&
    effectivePrice !== null;

  useEffect(() => {
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = 'hidden';

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape' && !submitLock.current) onClose();
    }

    window.addEventListener('keydown', handleKeyDown);
    return () => {
      document.body.style.overflow = previousOverflow;
      window.removeEventListener('keydown', handleKeyDown);
      searchSequence.current += 1;
    };
  }, [onClose]);

  useEffect(() => {
    if (isRenewal || customerSearch.trim().length < 2) {
      searchSequence.current += 1;
      setCustomerResults([]);
      setCustomerSearchError(null);
      setIsSearchingCustomers(false);
      return;
    }

    const timer = window.setTimeout(() => {
      const requestId = ++searchSequence.current;
      setCustomerSearchError(null);
      setIsSearchingCustomers(true);
      searchMembershipSubscriptionCustomers(token, customerSearch)
        .then((results) => {
          if (searchSequence.current !== requestId) return;
          setCustomerResults(results);
          setCustomerSearchError(null);
        })
        .catch((requestError: unknown) => {
          if (searchSequence.current !== requestId) return;
          setCustomerResults([]);
          setCustomerSearchError(
            requestError instanceof ApiError
              ? requestError
              : new ApiError(0, t('Unable to search customers')),
          );
        })
        .finally(() => {
          if (searchSequence.current === requestId) setIsSearchingCustomers(false);
        });
    }, 300);

    return () => window.clearTimeout(timer);
  }, [customerSearch, isRenewal, t, token]);

  function requestClose() {
    if (!submitLock.current) onClose();
  }

  function updateBranch(branchId: string) {
    if (value) {
      setDraft((current) => ({
        ...current,
        purchaseBranchId: branchId,
        membershipPlanId: String(value.membershipPlanId),
      }));
      return;
    }

    const nextPlanId = options.plans.some(
      (plan) =>
        plan.id === Number(draft.membershipPlanId) &&
        plan.branches.some((branch) => branch.branchId === Number(branchId)),
    )
      ? draft.membershipPlanId
      : (options.plans
          .find((plan) => plan.branches.some((branch) => branch.branchId === Number(branchId)))
          ?.id.toString() ?? '');

    setDraft((current) => ({
      ...current,
      purchaseBranchId: branchId,
      membershipPlanId: nextPlanId,
    }));
  }

  function selectCustomer(customer: MembershipSubscriptionCustomerOption) {
    setDraft((current) => ({ ...current, customer }));
    setCustomerSearch('');
    setCustomerResults([]);
    setCustomerSearchError(null);
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (submitLock.current || !canSubmit) return;

    submitLock.current = true;
    setIsSubmitting(true);
    setError(null);

    try {
      const saved = value
        ? await renewMembershipSubscription(token, value, draft, options)
        : await createMembershipSubscription(token, draft, options);
      onSaved(saved);
    } catch (requestError) {
      setError(
        requestError instanceof ApiError
          ? requestError
          : new ApiError(0, t('Unable to save membership subscription')),
      );
    } finally {
      submitLock.current = false;
      setIsSubmitting(false);
    }
  }

  return (
    <div className="editor-backdrop" role="presentation" onMouseDown={requestClose}>
      <section
        aria-busy={isSubmitting}
        aria-labelledby="membership-subscription-editor-title"
        aria-modal="true"
        className="editor-panel membership-subscription-editor"
        onMouseDown={(event) => event.stopPropagation()}
        role="dialog"
      >
        <header className="editor-panel__header">
          <div>
            <span className="eyebrow">{t('Customer benefits')}</span>
            <h2 id="membership-subscription-editor-title">
              {isRenewal ? t('Renew membership') : t('Create membership subscription')}
            </h2>
            <p>
              {isRenewal
                ? t('Create a new immutable subscription linked to the current membership.')
                : t('Select an active customer, plan and authorized purchase branch.')}
            </p>
          </div>
          <ActionButton
            aria-label={t('Close membership subscription editor')}
            className="icon-button"
            disabled={isSubmitting}
            onClick={requestClose}
            type="button"
          >
            <Icon name="close" size={20} />
          </ActionButton>
        </header>

        {error && <InlineAlert title={error.title} message={error.message} />}

        <form className="editor-form subscription-form" onSubmit={handleSubmit}>
          <section className="subscription-form-section">
            <header>
              <h3>{t('Customer')}</h3>
              <p>{t('The customer must be active in the current salon.')}</p>
            </header>

            {draft.customer ? (
              <article className="selected-customer-card">
                <span className="avatar">{initials(draft.customer.fullName)}</span>
                <span>
                  <strong>{draft.customer.fullName}</strong>
                  <small>
                    {draft.customer.code} · {draft.customer.mobile}
                  </small>
                </span>
                {!isRenewal && (
                  <ActionButton
                    disabled={isSubmitting}
                    onClick={() => setDraft((current) => ({ ...current, customer: null }))}
                    type="button"
                  >
                    {t('Change')}
                  </ActionButton>
                )}
              </article>
            ) : (
              <div className="customer-lookup">
                <Field
                  error={getFieldError(customerSearchError?.fieldErrors ?? {}, 'search')}
                  htmlFor="subscription-customer-search"
                  label={t('Search customer')}
                >
                  <TextInput
                    autoComplete="off"
                    autoFocus
                    disabled={isSubmitting}
                    id="subscription-customer-search"
                    maxLength={100}
                    onChange={(event) => {
                      setCustomerSearchError(null);
                      setCustomerSearch(event.target.value);
                    }}
                    placeholder={t('Name, customer code or mobile')}
                    value={customerSearch}
                  />
                </Field>

                {customerSearchError && (
                  <InlineAlert
                    title={customerSearchError.title}
                    message={customerSearchError.message}
                  />
                )}
                {isSearchingCustomers && (
                  <p className="customer-search-state">{t('Searching customers…')}</p>
                )}
                {!isSearchingCustomers &&
                  !customerSearchError &&
                  customerSearch.trim().length >= 2 && (
                    <div className="customer-search-results">
                      {customerResults.length ? (
                        customerResults.map((customer) => (
                          <ActionButton
                            key={customer.id}
                            onClick={() => selectCustomer(customer)}
                            type="button"
                          >
                            <strong>{customer.fullName}</strong>
                            <small>
                              {customer.code} · {customer.mobile}
                            </small>
                          </ActionButton>
                        ))
                      ) : (
                        <p>{t('No active customers matched this search.')}</p>
                      )}
                    </div>
                  )}
              </div>
            )}
          </section>

          <section className="subscription-form-section">
            <header>
              <h3>{t('Membership details')}</h3>
              <p>{t('Price and expiry are calculated from the current branch plan.')}</p>
            </header>

            <div className="form-grid form-grid--two">
              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'purchaseBranchId')}
                htmlFor="subscription-branch"
                label={t('Purchase branch')}
              >
                <span className="select-shell">
                  <SelectInput
                    disabled={isSubmitting}
                    id="subscription-branch"
                    onChange={(event) => updateBranch(event.target.value)}
                    required
                    value={draft.purchaseBranchId}
                  >
                    <option value="">{t('Select branch')}</option>
                    {manageableBranches.map((branch) => (
                      <option key={branch.id} value={branch.id}>
                        {branch.name} · {branch.code}
                      </option>
                    ))}
                  </SelectInput>
                </span>
              </Field>

              <Field
                error={getFieldError(error?.fieldErrors ?? {}, 'membershipPlanId')}
                htmlFor="subscription-plan"
                label={t('Membership plan')}
              >
                <span className="select-shell">
                  <SelectInput
                    disabled={isSubmitting || isRenewal}
                    id="subscription-plan"
                    onChange={(event) =>
                      setDraft((current) => ({ ...current, membershipPlanId: event.target.value }))
                    }
                    required
                    value={draft.membershipPlanId}
                  >
                    <option value="">{t('Select plan')}</option>
                    {availablePlans.map((plan) => (
                      <option key={plan.id} value={plan.id}>
                        {plan.nameEnglish} · {plan.code}
                      </option>
                    ))}
                  </SelectInput>
                </span>
              </Field>
            </div>

            <Field
              error={getFieldError(error?.fieldErrors ?? {}, 'startDate')}
              htmlFor="subscription-start-date"
              label={t('Start date')}
            >
              <DateInput
                disabled={isSubmitting}
                id="subscription-start-date"
                min={minimumStartDate}
                onChange={(isoDate) => setDraft((current) => ({ ...current, startDate: isoDate }))}
                required
                type="date"
                value={draft.startDate}
              />
            </Field>

            {selectedPlan && effectivePrice !== null ? (
              <div className="subscription-preview">
                <span>
                  <small>{t('Current branch price')}</small>
                  <strong>
                    {options.currencySymbol} {effectivePrice.toFixed(options.currencyDecimalDigits)}
                  </strong>
                  <small>{options.currencyCode}</small>
                </span>
                <span>
                  <small>{t('Validity')}</small>
                  <strong>{selectedPlan.validityDays}</strong>
                  <small>{t('days')}</small>
                </span>
                <span>
                  <small>{t('Service discount')}</small>
                  <strong>{selectedPlan.discountPercentage.toFixed(2)}%</strong>
                </span>
                <span>
                  <small>{t('Expiry date')}</small>
                  <strong>{formatDate(expiryDate) || '—'}</strong>
                </span>
              </div>
            ) : (
              <InlineAlert
                message={
                  isRenewal
                    ? t(
                        'The original membership plan is not currently available in a branch you can manage.',
                      )
                    : t('Select a branch and an available membership plan.')
                }
                title={t('Plan availability required')}
                tone="info"
              />
            )}

            {isRenewal && value && (
              <InlineAlert
                message={t(
                  'The new subscription will be linked to {plan} ending {date}. The old record will not be changed.',
                  {
                    plan: value.planCode,
                    date: formatDate(value.expiryDate),
                  },
                )}
                title={t('Immutable renewal')}
                tone="info"
              />
            )}
          </section>

          <footer className="editor-panel__actions">
            <ActionButton
              disabled={isSubmitting}
              onClick={requestClose}
              type="button"
              variant="ghost"
            >
              {t('Cancel')}
            </ActionButton>
            <ActionButton disabled={!canSubmit} isLoading={isSubmitting} type="submit">
              {isRenewal ? t('Create renewal') : t('Create subscription')}
            </ActionButton>
          </footer>
        </form>
      </section>
    </div>
  );
}

function maxDate(first: string, second: string): string {
  return first >= second ? first : second;
}

function initials(value: string): string {
  return value
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('');
}

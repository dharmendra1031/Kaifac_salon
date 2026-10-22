import { type Dispatch, type SetStateAction } from 'react';
import { useLocale } from '../../app/LocaleProvider';
import { FormCard } from '../../shared/AdminSystem';
import { InputControl, TextAreaInput } from '../../shared/ui';
import type { EmployeeOptions } from './employeeTypes';
import { phoneHint, type EmployeeDraft } from './employeePageModel';

type EmployeeProfileFormProps = {
  employeeDraft: EmployeeDraft;
  setEmployeeDraft: Dispatch<SetStateAction<EmployeeDraft>>;
  options: EmployeeOptions | null;
  mobileTouched: boolean;
  setMobileTouched: (value: boolean) => void;
  mobileError: string | null;
  fieldError: (name: string) => string | undefined;
};

export function EmployeeProfileForm({
  employeeDraft, setEmployeeDraft, options, mobileTouched,
  setMobileTouched, mobileError, fieldError,
}: EmployeeProfileFormProps) {
  const { t, locale } = useLocale();
  return (
    <FormCard
      title={t(employeeDraft.id ? 'Edit employee' : 'Add employee')}
      description={t('Profile and contact information.')}
    >
      <div className="phase2-grid">
        <label className={fieldError('code') ? 'has-error' : ''} htmlFor="employee-code">
          {t('Employee code')}

          <InputControl
            aria-invalid={Boolean(fieldError('code'))}
            disabled
            id="employee-code"
            value={employeeDraft.code}
          />
          {fieldError('code') && (
            <small className="field-error">{t(fieldError('code') ?? '')}</small>
          )}
        </label>
        <label className={fieldError('hireDate') ? 'has-error' : ''} htmlFor="employee-hire-date">
          {t('Hire date')}
          <InputControl
            aria-invalid={Boolean(fieldError('hireDate'))}
            id="employee-hire-date"
            required
            type="date"
            value={employeeDraft.hireDate}
            onChange={(event) =>
              setEmployeeDraft((draft) => ({
                ...draft,
                hireDate: event.target.value,
              }))
            }
          />
          {fieldError('hireDate') && (
            <small className="field-error">
              {t(fieldError('hireDate') ?? '')}
            </small>
          )}
        </label>
        <label className={fieldError('nameEnglish') ? 'has-error' : ''} htmlFor="employee-name-en">
          {t('English name')}
          <InputControl
            aria-invalid={Boolean(fieldError('nameEnglish'))}
            id="employee-name-en"
            required
            value={employeeDraft.nameEnglish}
            onChange={(event) =>
              setEmployeeDraft((draft) => ({
                ...draft,
                nameEnglish: event.target.value,
              }))
            }
            onBlur={() =>
              setEmployeeDraft((draft) => {
                if (
                  draft.nameArabic.trim() ||
                  !draft.nameEnglish.trim()
                ) {
                  return draft;
                }

                return {
                  ...draft,
                  nameArabic: draft.nameEnglish.trim(),
                };
              })
            }
          />
          {fieldError('nameEnglish') && (
            <small className="field-error">
              {t(fieldError('nameEnglish') ?? '')}
            </small>
          )}
        </label>
        <label className={fieldError('nameArabic') ? 'has-error' : ''} htmlFor="employee-name-ar">
          {t('Arabic name')}
          <InputControl
            aria-invalid={Boolean(fieldError('nameArabic'))}
            dir="rtl"
            id="employee-name-ar"
            required
            value={employeeDraft.nameArabic}
            onChange={(event) =>
              setEmployeeDraft((draft) => ({
                ...draft,
                nameArabic: event.target.value,
              }))
            }
          />
          {fieldError('nameArabic') && (
            <small className="field-error">
              {t(fieldError('nameArabic') ?? '')}
            </small>
          )}
        </label>
        <label className={mobileTouched && mobileError ? 'has-error' : ''} htmlFor="employee-mobile">
          {t('Mobile')}
          <div className="employee-phone-input">
            <span>{options?.phoneCountryCode}</span>
            <InputControl
              aria-describedby="employee-mobile-hint"
              aria-invalid={Boolean(mobileTouched && mobileError)}
              autoComplete="off"
              id="employee-mobile"
              inputMode="numeric"
              maxLength={options?.phoneMaxLength ?? 30}
              pattern="[0-9]*"
              value={employeeDraft.mobile}
              onBlur={() => setMobileTouched(true)}
              onChange={(event) =>
                setEmployeeDraft((draft) => ({
                  ...draft,
                  mobile: event.target.value.replace(/\D/g, ''),
                }))
              }
            />
          </div>
          <small
            className={mobileTouched && mobileError ? 'field-error' : ''}
            id="employee-mobile-hint"
          >
            {mobileTouched && mobileError ? t(mobileError) : phoneHint(options)}
          </small>
        </label>
        <label className={fieldError('email') ? 'has-error' : ''} htmlFor="employee-email">
          {t('Email')}
          <InputControl
            aria-invalid={Boolean(fieldError('email'))}
            autoComplete="off"
            id="employee-email"
            type="email"
            value={employeeDraft.email}
            onChange={(event) =>
              setEmployeeDraft((draft) => ({
                ...draft,
                email: event.target.value,
              }))
            }
          />
          {fieldError('email') && (
            <small className="field-error">{t(fieldError('email') ?? '')}</small>
          )}
        </label>
        <label htmlFor="employee-job-title-en">
          {t('English job title')}
          <InputControl
            id="employee-job-title-en"
            value={employeeDraft.jobTitleEnglish}
            onChange={(event) =>
              setEmployeeDraft((draft) => ({
                ...draft,
                jobTitleEnglish: event.target.value,
              }))
            }
            onBlur={() =>
              setEmployeeDraft((draft) => {
                if (
                  draft.jobTitleArabic.trim() ||
                  !draft.jobTitleEnglish.trim()
                ) {
                  return draft;
                }

                return {
                  ...draft,
                  jobTitleArabic: draft.jobTitleEnglish.trim(),
                };
              })
            }
          />
        </label>
        <label htmlFor="employee-job-title-ar">
          {t('Arabic job title')}
          <InputControl
            dir="rtl"
            id="employee-job-title-ar"
            value={employeeDraft.jobTitleArabic}
            onChange={(event) =>
              setEmployeeDraft((draft) => ({
                ...draft,
                jobTitleArabic: event.target.value,
              }))
            }
          />
        </label>
        <label className={fieldError('target') ? 'has-error' : ''} htmlFor="employee-target">
          {locale === 'ar' ? 'هدف المبيعات الشهري (د.ك)' : 'Monthly Sales Target (KWD)'}
          <InputControl
            aria-invalid={Boolean(fieldError('target'))}
            id="employee-target"
            inputMode="numeric"
            min={0}
            step={1}
            type="number"
            value={employeeDraft.target}
            onChange={(event) =>
              setEmployeeDraft((draft) => ({
                ...draft,
                target: event.target.value,
              }))
            }
          />
          {fieldError('target') && (
            <small className="field-error">{t(fieldError('target') ?? '')}</small>
          )}
        </label>
      </div>
      <label>
        {t('Internal notes')}
        <TextAreaInput
          rows={3}
          value={employeeDraft.notes}
          onChange={(event) =>
            setEmployeeDraft((draft) => ({
              ...draft,
              notes: event.target.value,
            }))
          }
        />
      </label>
    </FormCard>
  );
}

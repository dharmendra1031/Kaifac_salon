import { formatDate } from '../../../../shared/dateFormat';
import { FormCard } from '../../shared/AdminSystem';
import type { EmployeeAvailabilityRule, EmployeeDetails, EmployeeShift } from './employeeTypes';
import { dayNames, type EmployeeWorkspaceTab } from './employeePageModel';

interface ReadOnlyEmployeeProfileProps {
  employee: EmployeeDetails;
  availability: EmployeeAvailabilityRule[];
  shifts: EmployeeShift[];
  locale: string;
  t: (key: string) => string;
  tab: EmployeeWorkspaceTab;
}

/** Display-only employee workspace used when the current role cannot manage employees. */
export function ReadOnlyEmployeeProfile({
  employee,
  availability,
  shifts,
  locale,
  t,
  tab,
}: ReadOnlyEmployeeProfileProps) {
  return (
    <div className="employee-readonly-grid">
      {tab === 'profile' && (
        <FormCard title={t('Employee profile')} description={t('Profile and contact information.')}>
          <dl className="employee-readonly-details">
            <div>
              <dt>{t('Employee code')}</dt>
              <dd>{employee.code}</dd>
            </div>
            <div>
              <dt>{t('Name')}</dt>
              <dd>{locale === 'ar' ? employee.nameArabic : employee.nameEnglish}</dd>
            </div>
            <div>
              <dt>{t('Mobile')}</dt>
              <dd>{employee.mobileNormalized || '—'}</dd>
            </div>
            <div>
              <dt>{t('Email')}</dt>
              <dd>{employee.emailNormalized || '—'}</dd>
            </div>
            <div>
              <dt>{t('Hire date')}</dt>
              <dd>{formatDate(employee.hireDate)}</dd>
            </div>
            <div>
              <dt>{t('Job title')}</dt>
              <dd>
                {(locale === 'ar' ? employee.jobTitleArabic : employee.jobTitleEnglish) || '—'}
              </dd>
            </div>
          </dl>
        </FormCard>
      )}

      {tab === 'branches' && (
        <>
          <FormCard
            title={t('Branch assignments')}
            description={t('Assigned and primary branches.')}
          >
            <div className="phase2-record-list">
              {employee.branches
                .filter((branch) => branch.isActive)
                .map((branch) => (
                  <article key={branch.id}>
                    <span>
                      <strong>{branch.branchName}</strong>
                      <small>{branch.isPrimary ? t('Primary') : branch.branchCode}</small>
                    </span>
                  </article>
                ))}
            </div>
          </FormCard>
          <FormCard
            title={t('Service skills')}
            description={t('Services this employee can perform.')}
          >
            <div className="phase2-record-list">
              {employee.skills
                .filter((skill) => skill.isActive)
                .map((skill) => (
                  <article key={skill.id}>
                    <span>
                      <strong>
                        {locale === 'ar' ? skill.serviceNameArabic : skill.serviceNameEnglish}
                      </strong>
                      <small>
                        {t('Level')} {skill.proficiencyLevel}
                      </small>
                    </span>
                  </article>
                ))}
            </div>
          </FormCard>
        </>
      )}

      {tab === 'availability' && (
        <FormCard
          title={t('Availability')}
          description={t('Recurring working hours and branch scope.')}
        >
          {availability.length === 0 ? (
            <div className="employee-empty-state">{t('No availability rules configured yet.')}</div>
          ) : (
            <div className="phase2-record-list">
              {availability.map((rule) => (
                <article key={rule.id}>
                  <span>
                    <strong>
                      {t(dayNames[rule.dayOfWeek] ?? '')} · {rule.startTime.slice(0, 5)}–
                      {rule.endTime.slice(0, 5)}
                    </strong>
                    <small>{rule.branchName ?? t('All assigned branches')}</small>
                  </span>
                </article>
              ))}
            </div>
          )}
        </FormCard>
      )}

      {tab === 'shifts' && (
        <FormCard title={t('Shifts')} description={t('Date-specific employee schedule changes.')}>
          {shifts.length === 0 ? (
            <div className="employee-empty-state">
              {t('No shifts scheduled for the next 30 days.')}
            </div>
          ) : (
            <div className="phase2-record-list">
              {shifts.map((shift) => (
                <article key={shift.id}>
                  <span>
                    <strong>
                      {formatDate(shift.shiftDate)} · {shift.startTime.slice(0, 5)}–
                      {shift.endTime.slice(0, 5)}
                    </strong>
                    <small>{shift.branchName}</small>
                  </span>
                </article>
              ))}
            </div>
          )}
        </FormCard>
      )}
    </div>
  );
}

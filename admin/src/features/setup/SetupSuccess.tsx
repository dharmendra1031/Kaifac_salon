import { useLocale, LanguageSelect } from '../../app/LocaleProvider';
import type { InitializeSalonResponse } from '../../core/types';
import { ActionButton, AuthLayout, Icon } from '../../shared/ui';

export function SetupSuccess({
  result,
  onContinue,
}: {
  result: InitializeSalonResponse;
  onContinue: () => void;
}) {
  const { t } = useLocale();
  return (
    <AuthLayout
      eyebrow={t('Workspace ready')}
      title={t('Your salon command centre is live.')}
      description={t(
        'The secure owner account, main branch and country settings have been created successfully.',
      )}
      points={[
        {
          icon: 'shield',
          title: t('Owner access secured'),
          description: t('Password hashing and role permissions are active.'),
        },
        {
          icon: 'branch',
          title: t('Main branch connected'),
          description: t('Branch-aware operations are ready for the next modules.'),
        },
        {
          icon: 'globe',
          title: t('Country profile applied'),
          description: t('{country} defaults and language settings are active.', {
            country: result.countryCode,
          }),
        },
      ]}
    >
      <div className="form-container form-container--compact">
        <div className="login-language-control">
          <LanguageSelect />
        </div>
        <div className="success-hero">
          <span className="success-hero__icon">
            <Icon name="check" size={28} />
          </span>
          <span className="eyebrow">{t('Initial setup complete')}</span>
          <h2>{t('{salonCode} is ready', { salonCode: result.salonCode })}</h2>
          <p>{t('Your owner can now sign in and continue from the protected admin dashboard.')}</p>
        </div>
        <div className="result-grid">
          <div>
            <small>{t('Salon code')}</small>
            <strong>{result.salonCode}</strong>
          </div>
          <div>
            <small>{t('Main branch')}</small>
            <strong>{result.branchCode}</strong>
          </div>
          <div>
            <small>{t('Default language')}</small>
            <strong>{result.defaultLanguageCode.toUpperCase()}</strong>
          </div>
          <div>
            <small>{t('Country')}</small>
            <strong>{result.countryCode}</strong>
          </div>
        </div>
        <ActionButton onClick={onContinue} trailingIcon="arrow">
          {t('Continue to owner sign in')}
        </ActionButton>
      </div>
    </AuthLayout>
  );
}

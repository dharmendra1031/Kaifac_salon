import { useLocale } from '../../app/LocaleProvider';
import { PageHeader } from '../../shared/PageHeader';
import { AppointmentsPage } from './AppointmentsPage';

export function ShopifyAppointmentsPage() {
  const { t } = useLocale();

  return (
    <div className="shopify-appointments-page">
      <div className="dashboard-content shopify-appointments-page__header">
        <PageHeader
          breadcrumbs={[t('Operations')]}
          title={t('Appointments')}
          subtitle={t('Schedule visits, manage walk-ins and review appointment status from one calendar and list workspace.')}
        />
      </div>
      <AppointmentsPage />
    </div>
  );
}

import { PageHeader } from '../../shared/PageHeader';
import { AppointmentsPage } from './AppointmentsPage';

export function ShopifyAppointmentsPage() {
  return (
    <div className="shopify-appointments-page">
      <div className="dashboard-content shopify-appointments-page__header">
        <PageHeader
          breadcrumbs={['Operations']}
          title="Appointments"
          subtitle="Schedule visits, manage walk-ins and review appointment status from one calendar and list workspace."
        />
      </div>
      <AppointmentsPage />
    </div>
  );
}

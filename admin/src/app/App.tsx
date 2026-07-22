import { type PropsWithChildren, useEffect, useState } from 'react';
import {
  BrowserRouter,
  Navigate,
  Route,
  Routes,
} from 'react-router';
import { ApiError, apiBaseUrl, apiRequest } from '../core/apiClient';
import { administrationConsolePermissions } from '../core/permissions';
import type { InitialSetupStatus } from '../core/types';
import { AdministrationPage } from '../features/administration/AdministrationPage';
import { ShopifyAppointmentsPage } from '../features/appointments/ShopifyAppointmentsPage';
import { AttendancePage } from '../features/attendance/AttendancePage';
import { LoginPage } from '../features/auth/LoginPage';
import { CustomersPage } from '../features/customers/CustomersPage';
import { CommissionsPage } from '../features/commissions/CommissionsPage';
import { DashboardPage } from '../features/dashboard/DashboardPage';
import { EmployeesPage } from '../features/employees/EmployeesPage';
import { InventoryPurchasePage } from '../features/inventory/InventoryPurchasePage';
import { LoyaltyPage } from '../features/loyalty/LoyaltyPage';
import { MembershipPlansPage } from '../features/membershipPlans/MembershipPlansPage';
import { MembershipSubscriptionsPage } from '../features/membershipSubscriptions/MembershipSubscriptionsPage';
import { ProductsPage } from '../features/products/ProductsPage';
import { PayrollPage } from '../features/payroll/PayrollPage';
import { ServicePackagesPage } from '../features/servicePackages/ServicePackagesPage';
import { ServicesPage } from '../features/services/ServicesPage';
import { SetupPage } from '../features/setup/SetupPage';
import { BrandMark, Button, Icon, PageLoader } from '../shared/ui';
import { AdminShell } from './AdminShell';
import { useAuth } from './AuthProvider';
import { useLocale } from './LocaleProvider';

export function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<StartupGate />} />
        <Route path="/setup" element={<SetupPage />} />
        <Route path="/login" element={<LoginPage />} />
        <Route
          element={
            <ProtectedRoute>
              <AdminShell />
            </ProtectedRoute>
          }
        >
          <Route path="/dashboard" element={<DashboardPage />} />
          <Route path="/services" element={<PermissionRoute required={['services.view']}><ServicesPage /></PermissionRoute>} />
          <Route path="/service-packages" element={<PermissionRoute required={['services.view']}><ServicePackagesPage /></PermissionRoute>} />
          <Route path="/customers" element={<PermissionRoute required={['customers.view']}><CustomersPage /></PermissionRoute>} />
          <Route path="/membership-plans" element={<PermissionRoute required={['membership.view']}><MembershipPlansPage /></PermissionRoute>} />
          <Route
            path="/membership-subscriptions"
            element={<PermissionRoute required={['membership.view']}><MembershipSubscriptionsPage /></PermissionRoute>}
          />
          <Route path="/loyalty" element={<PermissionRoute required={['loyalty.view']}><LoyaltyPage /></PermissionRoute>} />
          <Route path="/employees" element={<PermissionRoute required={['employees.view']}><EmployeesPage /></PermissionRoute>} />
          <Route path="/attendance" element={<PermissionRoute required={['attendance.view']}><AttendancePage /></PermissionRoute>} />
          <Route path="/commissions" element={<PermissionRoute required={['commission.view']}><CommissionsPage /></PermissionRoute>} />
          <Route path="/payroll" element={<PermissionRoute required={['payroll.view']}><PayrollPage /></PermissionRoute>} />
          <Route path="/products" element={<PermissionRoute required={['products.view']}><ProductsPage /></PermissionRoute>} />
          <Route
            path="/inventory"
            element={
              <PermissionRoute anyOf={['inventory.view', 'purchase.view', 'products.view']}>
                <InventoryPurchasePage />
              </PermissionRoute>
            }
          />
          <Route path="/appointments" element={<PermissionRoute required={['appointments.view']}><ShopifyAppointmentsPage /></PermissionRoute>} />
          <Route path="/administration" element={<PermissionRoute required={administrationConsolePermissions}><AdministrationPage /></PermissionRoute>} />
        </Route>
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </BrowserRouter>
  );
}

function StartupGate() {
  const { session, isBootstrapping } = useAuth();
  const { t } = useLocale();
  const [status, setStatus] = useState<InitialSetupStatus | null>(null);
  const [error, setError] = useState<ApiError | null>(null);
  const [retryKey, setRetryKey] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    let isMounted = true;
    setStatus(null);
    setError(null);

    apiRequest<InitialSetupStatus>('/api/setup/status', { signal: controller.signal })
      .then((response) => {
        if (!isMounted) return;
        if (!isInitialSetupStatus(response)) {
          throw new ApiError(502, t('Invalid setup status'), t('The server returned an invalid setup status response.'));
        }
        setStatus(response);
      })
      .catch((requestError: unknown) => {
        if (!isMounted || controller.signal.aborted) return;
        setError(
          requestError instanceof ApiError
            ? requestError
            : new ApiError(0, t('Cannot connect to the API')),
        );
      });

    return () => {
      isMounted = false;
      controller.abort();
    };
  }, [retryKey, t]);

  if (isBootstrapping || (!status && !error)) {
    return <PageLoader label={t('Checking salon setup')} />;
  }

  if (error) {
    return (
      <main className="connection-page">
        <div className="connection-card">
          <BrandMark />
          <span className="connection-card__icon"><Icon name="alert" size={28} /></span>
          <span className="eyebrow">{t('Connection required')}</span>
          <h1>{t('We could not reach the Kaifac API.')}</h1>
          <p>{t(error.message)}</p>
          <div className="connection-card__details">
            <small>{t('Configured API')}</small>
            <code dir="ltr">{apiBaseUrl}</code>
          </div>
          <Button onClick={() => setRetryKey((value) => value + 1)} leadingIcon="arrow">
            {t('Try again')}
          </Button>
        </div>
      </main>
    );
  }

  if (!status?.isSetupCompleted) {
    return <Navigate to="/setup" replace />;
  }

  return <Navigate to={session ? '/dashboard' : '/login'} replace />;
}

function ProtectedRoute({ children }: PropsWithChildren) {
  const { session, isBootstrapping } = useAuth();
  const { t } = useLocale();

  if (isBootstrapping) {
    return <PageLoader label={t('Verifying secure session')} />;
  }

  if (!session) {
    return <Navigate to="/login" replace />;
  }

  return children;
}

function PermissionRoute({
  required = [],
  anyOf = [],
  children,
}: PropsWithChildren<{ required?: readonly string[]; anyOf?: readonly string[] }>) {
  const { session } = useAuth();
  const { t } = useLocale();
  const granted = new Set(session?.user.permissions ?? []);
  const missingRequired = required.filter((permission) => !granted.has(permission));
  const hasAnyRequired = anyOf.length === 0 || anyOf.some((permission) => granted.has(permission));

  if (missingRequired.length === 0 && hasAnyRequired) return children;

  const missing = [
    ...missingRequired,
    ...(!hasAnyRequired ? [`any of: ${anyOf.join(', ')}`] : []),
  ];

  return (
    <section className="dashboard-content">
      <div className="connection-card">
        <span className="connection-card__icon"><Icon name="shield" size={28} /></span>
        <span className="eyebrow">{t('Access denied')}</span>
        <h1>{t('You do not have permission to open this module.')}</h1>
        <p>{t('Ask the salon owner to update your active role and branch access.')}</p>
        <div className="connection-card__details">
          <small>{t('Missing permissions')}</small>
          <code dir="ltr">{missing.join(', ')}</code>
        </div>
        <Button onClick={() => window.history.back()} variant="secondary">
          {t('Go back')}
        </Button>
      </div>
    </section>
  );
}

function isInitialSetupStatus(value: unknown): value is InitialSetupStatus {
  return Boolean(value && typeof value === 'object' &&
    typeof (value as Partial<InitialSetupStatus>).isSetupCompleted === 'boolean');
}
